using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.SceneManagement;

/// <summary>
/// Proves a level can be cleared, and with what score, by playing it.
///
/// In Play mode it drives the real game through the same calls the player's drag
/// and tap make (Launcher.SetAim / Release, GameFlow.TriggerAbility), at many times
/// normal speed. For each shot it tries a set of candidate aims at whatever is still
/// standing, keeps the one that does best, and moves on. The sequence it ends with is
/// then replayed several times; the lowest score sets the star thresholds, and both
/// are written to LevelSolutions.json.
///
/// Enter Play mode, then Tools > Game > Prove All Levels (or LevelProver.Begin(index, true)).
/// </summary>
public static class LevelProver
{
    const float kSearchSpeed = 40f;
    public static float VerifySpeed = 10f;
    const int kVerifyRuns = 3;

    class TrialResult
    {
        public int enemiesLeft;
        public int score;
        public int stars;
        public int shotsUsed;
        public bool won;
        public List<Vector3> alive = new List<Vector3>();
        /// <summary>Targets left and score after each shot, for comparing one play-through with another.</summary>
        public string trace = "";
    }

    static readonly Stack<IEnumerator> sStack = new Stack<IEnumerator>();
    static readonly List<string> sLog = new List<string>();
    static string sStatus = "idle";
    static int sRestTimeouts;

    public static bool Running { get { return sStack.Count > 0; } }
    public static string Status { get { return sStatus; } }
    public static string Log { get { return string.Join("\n", sLog); } }

    [MenuItem("Tools/Game/Prove All Levels")]
    static void ProveAllMenu() { Debug.Log(Begin(-1, true)); }

    /// <summary>Starts proving one level (or all with -1). With search off, it only replays the stored solution.</summary>
    public static string Begin(int levelIndex, bool search)
    {
        if (!Application.isPlaying) return "Enter Play mode first.";
        if (Running) return "Already running: " + sStatus;
        sLog.Clear();
        sStack.Push(Main(levelIndex, search));
        EditorApplication.update -= Step;
        EditorApplication.update += Step;
        return "started";
    }

    public static void Stop()
    {
        sStack.Clear();
        EditorApplication.update -= Step;
        Finish();
        sStatus = "stopped";
    }

    // ---- A fresh physics world for every play-through -----------------------------------------
    //
    // The engine's default physics world outlives a scene reload, and what was created and destroyed
    // in it before changes the order contacts are solved in, so the same shots can end differently
    // from one reload to the next. Each play-through here is loaded with a physics world of its own,
    // stepped at the point in the fixed update where the default one would be.

    static PhysicsScene sPhysics;
    static bool sStepping;

    static void SetStepping(bool on)
    {
        if (on == sStepping) return;
        sStepping = on;
        PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
        for (int i = 0; i < loop.subSystemList.Length; i++)
        {
            if (loop.subSystemList[i].type != typeof(FixedUpdate)) continue;
            var systems = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList);
            systems.RemoveAll(system => system.type == typeof(LevelProver));
            if (on)
            {
                int after = systems.FindIndex(system => system.type == typeof(FixedUpdate.PhysicsFixedUpdate));
                systems.Insert(after + 1, new PlayerLoopSystem { type = typeof(LevelProver), updateDelegate = StepPhysics });
            }
            loop.subSystemList[i].subSystemList = systems.ToArray();
        }
        PlayerLoop.SetPlayerLoop(loop);
    }

    static void StepPhysics()
    {
        if (!Application.isPlaying || !sPhysics.IsValid() || sPhysics == Physics.defaultPhysicsScene) return;
        if (Time.fixedDeltaTime > 0f && Time.timeScale > 0f) sPhysics.Simulate(Time.fixedDeltaTime);
    }

    // A tiny coroutine runner: yielding an IEnumerator runs it to the end first.
    static void Step()
    {
        if (!Application.isPlaying) { Stop(); return; }
        try
        {
            while (sStack.Count > 0)
            {
                IEnumerator top = sStack.Peek();
                if (!top.MoveNext()) { sStack.Pop(); continue; }
                if (top.Current is IEnumerator child) { sStack.Push(child); continue; }
                return;
            }
        }
        catch (System.Exception e)
        {
            sLog.Add("EXCEPTION " + e);
            Debug.LogException(e);
            sStack.Clear();
        }
        if (sStack.Count == 0)
        {
            EditorApplication.update -= Step;
            Finish();
            sStatus = "done";
        }
    }

    // Back to the ordinary game: the default physics world and the menu.
    static void Finish()
    {
        SetStepping(false);
        if (!Application.isPlaying) return;
        if (GameFlow.Instance != null) GameFlow.Instance.TimeScaleOverride = 0f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    static IEnumerator Main(int levelIndex, bool search)
    {
        LevelCatalog catalog = GameFlow.Instance.Catalog;
        // The prover must not be slowed by the first-time hints.
        SaveData.TutorialDone = true;
        foreach (LevelDefinition level in catalog.levels)
            foreach (ProjectileDefinition shot in level.shots) SaveData.MarkTaught(shot.id);

        LevelSolutions.File file = LevelSolutions.Load();
        for (int i = 0; i < catalog.Count; i++)
        {
            if (levelIndex >= 0 && i != levelIndex) continue;
            LevelDefinition level = catalog[i];
            LevelSolutions.Entry entry = LevelSolutions.Find(file, level.id);
            if (search || entry == null)
            {
                var found = new List<LevelSolutions.Shot>();
                yield return Search(i, level, found);
                if (entry == null) { entry = new LevelSolutions.Entry { levelId = level.id }; file.levels.Add(entry); }
                entry.shots = found;
            }
            yield return Verify(i, level, entry);
            LevelSolutions.Save(file);
        }
        LevelSolutions.ApplyThresholds(catalog.levels);
        AssetDatabase.SaveAssets();
    }

    // ---- Search: one shot at a time, keep the best candidate ------------------------------

    static IEnumerator Search(int index, LevelDefinition level, List<LevelSolutions.Shot> solution)
    {
        var state = new TrialResult();
        yield return Trial(index, solution, state, kSearchSpeed);

        for (int shot = 0; shot < level.shots.Count && state.enemiesLeft > 0; shot++)
        {
            List<LevelSolutions.Shot> candidates = Candidates(level.shots[shot], state.alive);
            LevelSolutions.Shot best = null;
            TrialResult bestResult = null;
            for (int c = 0; c < candidates.Count; c++)
            {
                sStatus = level.id + " shot " + (shot + 1) + "/" + level.shots.Count + " candidate " + (c + 1) + "/" + candidates.Count;
                var attempt = new List<LevelSolutions.Shot>(solution) { candidates[c] };
                var result = new TrialResult();
                yield return Trial(index, attempt, result, kSearchSpeed);
                if (bestResult == null || Better(result, bestResult))
                {
                    best = candidates[c];
                    bestResult = result;
                }
                if (result.enemiesLeft == 0) break;
            }
            if (best == null)
            {
                sLog.Add(level.id + " shot " + (shot + 1) + ": nothing to aim at; still standing at " + string.Join(" ", state.alive.Select(p => p.ToString("F1"))));
                break;
            }
            solution.Add(best);
            state = bestResult;
            if (shot == level.shots.Count - 1 && state.enemiesLeft > 0)
                sLog.Add(level.id + " NOT CLEARED; still standing at " + string.Join(" ", state.alive.Select(p => p.ToString("F1"))));
            sLog.Add(level.id + " shot " + (shot + 1) + ": turn " + best.turn.ToString("F3") + " power " + best.power.ToString("F3") + " tap " + best.tap.ToString("F2")
                + " -> left " + state.enemiesLeft + " score " + state.score);
        }
    }

    static bool Better(TrialResult a, TrialResult b)
    {
        if (a.enemiesLeft != b.enemiesLeft) return a.enemiesLeft < b.enemiesLeft;
        return a.score > b.score;
    }

    // ---- Verify: replay the solution and set thresholds from the worst run ----------------

    static IEnumerator Verify(int index, LevelDefinition level, LevelSolutions.Entry entry)
    {
        int lowest = int.MaxValue;
        int wins = 0;
        int shotsUsed = 0;
        for (int run = 0; run < kVerifyRuns; run++)
        {
            sStatus = level.id + " verify " + (run + 1) + "/" + kVerifyRuns;
            var result = new TrialResult();
            yield return Trial(index, entry.shots, result, VerifySpeed);
            if (result.won) wins++;
            sLog.Add(level.id + " verify run " + (run + 1) + ":" + result.trace + (result.won ? " won " + result.score : " not cleared"));
            lowest = Mathf.Min(lowest, result.won ? result.score : 0);
            shotsUsed = Mathf.Max(shotsUsed, result.shotsUsed);
        }
        entry.score = lowest == int.MaxValue ? 0 : lowest;
        entry.shotsUsed = shotsUsed;
        entry.verifiedRuns = kVerifyRuns;
        if (wins == kVerifyRuns && entry.score > 0)
        {
            // Three stars a little under what this play-through reached every time; two well under.
            entry.threeStarScore = Mathf.FloorToInt(entry.score * 0.9f / 50f) * 50;
            entry.twoStarScore = Mathf.FloorToInt(entry.score * 0.7f / 50f) * 50;
        }
        else
        {
            entry.threeStarScore = 0;
            entry.twoStarScore = 0;
        }
        entry.verifiedThreeStarRuns = wins == kVerifyRuns ? kVerifyRuns : 0;
        if (sRestTimeouts > 0) sLog.Add(level.id + " note: fired " + sRestTimeouts + " times before the pile was fully at rest");
        sRestTimeouts = 0;
        sLog.Add(level.id + " VERIFY wins " + wins + "/" + kVerifyRuns + " lowest score " + entry.score + " shots " + shotsUsed + "/" + level.shots.Count
            + " -> stars at " + entry.twoStarScore + " / " + entry.threeStarScore);
    }

    // ---- One play-through of a list of shots -----------------------------------------------

    static IEnumerator Trial(int index, List<LevelSolutions.Shot> shots, TrialResult result, float speed)
    {
        // Reload straight into the level, skipping the menu and the fade.
        GameFlow old = GameFlow.Instance;
        const BindingFlags f = BindingFlags.NonPublic | BindingFlags.Static;
        typeof(GameFlow).GetField("sLevelIndex", f).SetValue(null, index);
        typeof(GameFlow).GetField("sSkipTitleOnLoad", f).SetValue(null, true);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex, new LoadSceneParameters(LoadSceneMode.Single, LocalPhysicsMode.Physics3D));
        while (GameFlow.Instance == null || GameFlow.Instance == old || GameFlow.Instance.Phase == GamePhase.Title) yield return null;

        GameFlow flow = GameFlow.Instance;
        sPhysics = flow.gameObject.scene.GetPhysicsScene();
        SetStepping(true);
        Launcher launcher = Object.FindFirstObjectByType<Launcher>();
        LevelBuilder builder = Object.FindFirstObjectByType<LevelBuilder>();
        flow.TimeScaleOverride = speed;

        int used = 0;
        foreach (LevelSolutions.Shot shot in shots)
        {
            while (flow.Phase != GamePhase.Aiming || !launcher.CanAim)
            {
                if (flow.Phase == GamePhase.Won || flow.Phase == GamePhase.Lost) break;
                yield return null;
            }
            if (flow.Phase != GamePhase.Aiming) break;

            // Wait for the pile to come fully to rest, as a patient player lining up a shot would.
            // Firing into something still creeping is what makes a play-through hard to repeat.
            float giveUp = Time.time + 20f;
            float ready = Time.time + 0.6f;
            while (flow.Phase == GamePhase.Aiming && Time.time < giveUp && (Time.time < ready || !builder.IsAtRest)) yield return null;
            if (Time.time >= giveUp) sRestTimeouts++;
            if (flow.Phase != GamePhase.Aiming) break;

            launcher.BeginAim();
            launcher.SetAim(shot.turn, shot.power);
            flow.ScheduleAbility(shot.tap);
            launcher.Release();
            used++;
            while (flow.Phase == GamePhase.Aiming) yield return null;
            while (flow.Phase == GamePhase.Flying || flow.Phase == GamePhase.Settling) yield return null;
            result.trace += " " + flow.EnemiesLeft + "/" + flow.Score;
        }
        // Let a pending win or loss land.
        float wait = 0f;
        while (flow.Phase != GamePhase.Aiming && flow.Phase != GamePhase.Won && flow.Phase != GamePhase.Lost && wait < 600f) { wait++; yield return null; }
        if (flow.EnemiesLeft == 0) while (flow.Phase != GamePhase.Won) yield return null;

        result.enemiesLeft = flow.EnemiesLeft;
        result.score = flow.Score;
        result.stars = flow.Stars;
        result.won = flow.Phase == GamePhase.Won;
        result.shotsUsed = used;
        result.alive.Clear();
        foreach (Enemy enemy in Object.FindObjectsByType<Enemy>())
            if (!enemy.Defeated) result.alive.Add(enemy.transform.position);
        flow.TimeScaleOverride = 0f;
    }

    // ---- Candidate aims ----------------------------------------------------------------------

    static List<LevelSolutions.Shot> Candidates(ProjectileDefinition definition, List<Vector3> alive)
    {
        var list = new List<LevelSolutions.Shot>();
        Launcher launcher = Object.FindFirstObjectByType<Launcher>();
        List<Vector3> ordered = alive.OrderBy(p => p.x).ToList();
        foreach (Vector3 enemy in ordered)
        {
            // The target itself, what it stands on, and what stands in front of it.
            Vector3 below = enemy + Vector3.down * 2.2f;
            Vector3 front = enemy + Vector3.left * 2.4f;
            Add(list, Solve(launcher, definition, enemy, -1f));
            if (below.y > 0.5f) Add(list, Solve(launcher, definition, below, -1f));
            Add(list, Solve(launcher, definition, front, -1f));
            switch (definition.ability)
            {
                case AbilityKind.Flap:
                    Add(list, Solve(launcher, definition, enemy, 0.5f));
                    Add(list, Solve(launcher, definition, enemy, 0.9f));
                    break;
                case AbilityKind.Drill:
                    Add(list, SolveDrill(launcher, definition, enemy, 3f));
                    Add(list, SolveDrill(launcher, definition, enemy, 7f));
                    break;
                case AbilityKind.Dive:
                    Add(list, SolveDive(launcher, definition, enemy));
                    break;
            }
        }
        // A drill flies straight, so also try lines through two targets at once.
        if (definition.ability == AbilityKind.Drill)
        {
            for (int i = 0; i < ordered.Count; i++)
                for (int j = i + 1; j < ordered.Count; j++)
                    if (Mathf.Abs(ordered[i].z - ordered[j].z) < 4f && (ordered[i] - ordered[j]).magnitude < 14f)
                        Add(list, SolveLine(launcher, definition, ordered[i], ordered[j]));
        }
        return list;
    }

    static void Add(List<LevelSolutions.Shot> list, LevelSolutions.Shot shot)
    {
        if (shot == null) return;
        foreach (LevelSolutions.Shot other in list)
            if (Mathf.Abs(other.turn - shot.turn) < 0.004f && Mathf.Abs(other.power - shot.power) < 0.004f && Mathf.Abs(other.tap - shot.tap) < 0.03f) return;
        list.Add(shot);
    }

    static float Bearing(Launcher launcher, Vector3 target)
    {
        Vector3 to = target - launcher.BasePosition;
        return Mathf.Atan2(-to.z, to.x) * Mathf.Rad2Deg;
    }

    // The aim whose flight passes closest to the target, with the ability used at a fixed time (or never).
    static LevelSolutions.Shot Solve(Launcher launcher, ProjectileDefinition definition, Vector3 target, float tap)
    {
        float bearing = Bearing(launcher, target);
        float best = float.MaxValue, bestYaw = 0f, bestPower = 0f;
        for (float yaw = bearing - 2f; yaw <= bearing + 2f; yaw += 0.5f)
        {
            if (Mathf.Abs(yaw) > launcher.MaxYaw) continue;
            for (float power = 0.14f; power <= 1f; power += 0.01f)
            {
                float miss = Simulate(launcher, definition, yaw, power, tap, target, out _);
                if (miss < best) { best = miss; bestYaw = yaw; bestPower = power; }
            }
        }
        if (best > 1.2f) return null;
        return new LevelSolutions.Shot { turn = bestYaw / launcher.MaxYaw, power = bestPower, tap = tap };
    }

    // A drill that is already boring when it reaches the target: the tap comes a set distance before it,
    // so the drill goes through whatever stands in the way.
    static LevelSolutions.Shot SolveDrill(Launcher launcher, ProjectileDefinition definition, Vector3 target, float lead)
    {
        float bearing = Bearing(launcher, target);
        float best = float.MaxValue, bestYaw = 0f, bestPower = 0f, bestTap = 0f;
        for (float yaw = bearing - 1.5f; yaw <= bearing + 1.5f; yaw += 0.5f)
        {
            if (Mathf.Abs(yaw) > launcher.MaxYaw) continue;
            for (float power = 0.14f; power <= 1f; power += 0.02f)
            {
                // When does the plain arc come within the lead distance of the target?
                float tap = FirstTimeWithin(launcher, definition, yaw, power, target, lead);
                if (tap <= 0f) continue;
                float miss = Simulate(launcher, definition, yaw, power, tap, target, out _);
                if (miss < best) { best = miss; bestYaw = yaw; bestPower = power; bestTap = tap; }
            }
        }
        if (best > 1f) return null;
        return new LevelSolutions.Shot { turn = bestYaw / launcher.MaxYaw, power = bestPower, tap = bestTap };
    }

    static float FirstTimeWithin(Launcher launcher, ProjectileDefinition definition, float yaw, float power, Vector3 target, float distance)
    {
        Vector3 position = launcher.TeePositionFor(yaw);
        Vector3 velocity = launcher.VelocityFor(yaw, power);
        const float dt = 0.02f;
        for (int i = 0; i < 320; i++)
        {
            velocity += Physics.gravity * dt;
            position += velocity * dt;
            // Only once it is on the way down, so the drill heads into the target and not over it.
            if (velocity.y < 0f && (position - target).magnitude <= distance) return i * dt;
            if (position.y < 0f) break;
        }
        return 0f;
    }

    // A drill that passes close to both targets: search the tap time as well as the aim.
    static LevelSolutions.Shot SolveLine(Launcher launcher, ProjectileDefinition definition, Vector3 first, Vector3 second)
    {
        float bearing = Bearing(launcher, (first + second) * 0.5f);
        float best = float.MaxValue, bestYaw = 0f, bestPower = 0f, bestTap = 0f;
        for (float yaw = bearing - 1.5f; yaw <= bearing + 1.5f; yaw += 0.5f)
        {
            if (Mathf.Abs(yaw) > launcher.MaxYaw) continue;
            for (float power = 0.14f; power <= 1f; power += 0.02f)
            {
                for (float tap = 0.2f; tap <= 1.8f; tap += 0.1f)
                {
                    float miss = Mathf.Max(Simulate(launcher, definition, yaw, power, tap, first, out _), Simulate(launcher, definition, yaw, power, tap, second, out _));
                    if (miss < best) { best = miss; bestYaw = yaw; bestPower = power; bestTap = tap; }
                }
            }
        }
        if (best > 1.3f) return null;
        return new LevelSolutions.Shot { turn = bestYaw / launcher.MaxYaw, power = bestPower, tap = bestTap };
    }

    // For a dive: fly over the target and tap when directly above it.
    static LevelSolutions.Shot SolveDive(Launcher launcher, ProjectileDefinition definition, Vector3 target)
    {
        float bearing = Bearing(launcher, target);
        float best = float.MaxValue, bestYaw = 0f, bestPower = 0f, bestTap = 0f;
        for (float yaw = bearing - 2f; yaw <= bearing + 2f; yaw += 0.5f)
        {
            if (Mathf.Abs(yaw) > launcher.MaxYaw) continue;
            for (float power = 0.2f; power <= 1f; power += 0.01f)
            {
                // Where does the plain arc pass over the target, and how high?
                Simulate(launcher, definition, yaw, power, -1f, target, out float overTime, true);
                if (overTime <= 0f) continue;
                // The dive keeps a little forward speed, so try starting it slightly either side of overhead.
                for (float tap = Mathf.Max(0.05f, overTime - 0.12f); tap <= overTime + 0.061f; tap += 0.02f)
                {
                    float miss = Simulate(launcher, definition, yaw, power, tap, target, out _);
                    if (miss < best) { best = miss; bestYaw = yaw; bestPower = power; bestTap = tap; }
                }
            }
        }
        if (best > 0.6f) return null;
        return new LevelSolutions.Shot { turn = bestYaw / launcher.MaxYaw, power = bestPower, tap = bestTap };
    }

    /// <summary>
    /// Steps a flight the way the physics engine does and returns how close it passes to the target.
    /// With <paramref name="overhead"/>, <paramref name="time"/> is when it is level with the target
    /// horizontally while at least 3 m above it (zero if it never is).
    /// </summary>
    static float Simulate(Launcher launcher, ProjectileDefinition definition, float yaw, float power, float tap, Vector3 target, out float time, bool overhead = false)
    {
        Vector3 position = launcher.TeePositionFor(yaw);
        Vector3 velocity = launcher.VelocityFor(yaw, power);
        const float dt = 0.02f;
        float closest = float.MaxValue;
        float closestFlat = float.MaxValue;
        float noGravityUntil = -1f;
        bool tapped = false;
        time = 0f;
        for (int i = 0; i < 320; i++)
        {
            float t = i * dt;
            if (!tapped && tap >= 0f && t >= tap)
            {
                tapped = true;
                velocity = AbilityMath.VelocityAfter(definition, velocity);
                noGravityUntil = t + AbilityMath.GravityFreeSeconds(definition);
            }
            if (t >= noGravityUntil) velocity += Physics.gravity * dt;
            position += velocity * dt;

            float distance = (position - target).magnitude;
            if (distance < closest) closest = distance;
            if (overhead)
            {
                float flat = new Vector2(position.x - target.x, position.z - target.z).magnitude;
                if (flat < closestFlat && position.y > target.y + 3f) { closestFlat = flat; time = t; }
            }
            if (position.y < 0f) break;
        }
        if (overhead && closestFlat > 1.5f) time = 0f;
        return closest;
    }
}
