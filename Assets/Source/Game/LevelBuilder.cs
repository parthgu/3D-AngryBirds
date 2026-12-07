using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns a LevelDefinition into the playfield and keeps track of what it spawned:
/// how many enemies, where the structure is, and whether anything is still moving.
/// </summary>
public class LevelBuilder : MonoBehaviour
{
    [SerializeField] float settledSpeed = 0.25f;
    [SerializeField] float toppleCheckInterval = 0.15f;

    readonly List<Block> mBlocks = new List<Block>();
    readonly List<Enemy> mEnemies = new List<Enemy>();
    float mNextToppleCheck;

    public int EnemyCount { get { return mEnemies.Count; } }
    public IReadOnlyList<Block> Blocks { get { return mBlocks; } }
    public IReadOnlyList<Enemy> Enemies { get { return mEnemies; } }

    /// <summary>Box around everything the level placed, for framing the camera.</summary>
    public Bounds ContentBounds { get; private set; }

    public void Build(LevelDefinition level)
    {
        bool any = false;
        Bounds bounds = new Bounds();

        foreach (var placement in level.blocks)
        {
            if (placement.block == null) continue;
            Quaternion rotation = Quaternion.Euler(placement.eulerAngles);
            mBlocks.Add(Block.Spawn(placement.block, placement.position, rotation, transform));
            Encapsulate(ref bounds, ref any, new Bounds(placement.position, rotation * placement.block.size));
        }

        foreach (var placement in level.enemies)
        {
            if (placement.enemy == null || placement.enemy.prefab == null) continue;
            Enemy enemy = Instantiate(placement.enemy.prefab, placement.position, Quaternion.Euler(0f, placement.yaw, 0f), transform);
            enemy.Init(placement.enemy);
            mEnemies.Add(enemy);
            Encapsulate(ref bounds, ref any, new Bounds(placement.position, Vector3.one * 2f));
        }

        ContentBounds = bounds;
    }

    static void Encapsulate(ref Bounds bounds, ref bool any, Bounds piece)
    {
        // A rotated size can come out negative on an axis; Bounds wants it positive.
        Vector3 size = piece.size;
        piece.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        if (any) bounds.Encapsulate(piece);
        else bounds = piece;
        any = true;
    }

    /// <summary>True when no block or enemy is moving faster than a crawl.</summary>
    public bool IsSettled
    {
        get
        {
            float limit = settledSpeed * settledSpeed;
            for (int i = 0; i < mBlocks.Count; i++)
            {
                if (mBlocks[i] == null) continue;   // broken
                Rigidbody body = mBlocks[i].Body;
                if (!body.IsSleeping() && body.linearVelocity.sqrMagnitude > limit) return false;
            }
            for (int i = 0; i < mEnemies.Count; i++)
            {
                Enemy enemy = mEnemies[i];
                if (enemy != null && !enemy.Body.IsSleeping() && enemy.Body.linearVelocity.sqrMagnitude > limit) return false;
            }
            return true;
        }
    }

    /// <summary>True when the physics engine has put every block and target to sleep: nothing will move until hit.</summary>
    public bool IsAtRest
    {
        get
        {
            for (int i = 0; i < mBlocks.Count; i++)
                if (mBlocks[i] != null && !mBlocks[i].Body.IsSleeping()) return false;
            for (int i = 0; i < mEnemies.Count; i++)
                if (mEnemies[i] != null && !mEnemies[i].Body.IsSleeping()) return false;
            return true;
        }
    }

    void Update()
    {
        if (Time.time < mNextToppleCheck) return;
        mNextToppleCheck = Time.time + toppleCheckInterval;
        var flow = GameFlow.Instance;
        if (flow == null) return;
        for (int i = 0; i < mBlocks.Count; i++)
        {
            if (mBlocks[i] != null && mBlocks[i].CheckToppled()) flow.ReportBlockToppled(mBlocks[i]);
        }
    }
}
