#!/usr/bin/env bash
# Build the WebGL version of the game and publish it to GitHub Pages.
#
#   tools/deploy-web.sh               build with Unity, then publish
#   tools/deploy-web.sh --skip-build  publish the build already in Build/web
#
# The build is pushed as a single commit to the `gh-pages` branch (replaced on
# every deploy, so old builds don't pile up in the repo). The first deploy also
# turns GitHub Pages on for the repo. Needs the `unity` and `gh` CLIs.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
out="$root/Build/web"
remote="${DEPLOY_REMOTE:-$(git -C "$root" remote get-url origin)}"

if [[ "${1:-}" != "--skip-build" ]]; then
  unity build "$root" --profile WebGL --output "$out"
fi
if [[ ! -f "$out/index.html" ]]; then
  echo "No web build found at $out" >&2
  exit 1
fi

stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
cp -R "$out/." "$stage/"
rm -f "$stage/unity-build.provenance.json"
touch "$stage/.nojekyll" # serve the files as-is, without Jekyll processing

git -C "$stage" init -q -b gh-pages
git -C "$stage" add -A
git -C "$stage" commit -q -m "Deploy web build from $(git -C "$root" rev-parse --short HEAD)"
git -C "$stage" push -q -f "$remote" gh-pages
echo "Pushed web build to gh-pages on $remote"

# Turn GitHub Pages on the first time, then print the public link.
if [[ -z "${DEPLOY_REMOTE:-}" ]] && command -v gh >/dev/null; then
  repo="$(cd "$root" && gh repo view --json nameWithOwner -q .nameWithOwner)"
  if ! gh api "repos/$repo/pages" >/dev/null 2>&1; then
    gh api -X POST "repos/$repo/pages" -f 'source[branch]=gh-pages' -f 'source[path]=/' >/dev/null
  fi
  echo "Live in a minute or two at: $(gh api "repos/$repo/pages" -q .html_url)"
fi
