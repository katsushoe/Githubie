# 0052: Read stdio as UTF-8 and always send release tags explicitly

## Status

Accepted, 2026-11-29.

## Context

Two change requests reported release failures through Githubie 2.2.4.1.

- Itoguruma: `github_release_update` with a Japanese body ended with `Connection closed`; an ASCII-only body succeeded. Hataori reproduced the same with `github_release_create`.
- Hataori: a draft created with an existing tag reported `untagged-…`, `github_release_publish(version)` could not find it, and after publication `releases/latest` still used the `untagged-…` name. Publishing Githubie 2.2.4.1 also left a tag named `untagged-…` on the default branch head.

The stdio bridge (`githubie mcp stdio`, also used by `githubiemcp stdio`) read `Console.In`, which decodes with the console input code page (932 on Japanese Windows). UTF-8 JSON containing non-ASCII text was corrupted, `JsonDocument.Parse` threw, and the bridge exited, which clients report as a closed connection. Every tool argument passed through stdio was affected, not only release bodies.

GitHub does not return drafts from `releases/tags/{tag}`. A PATCH to a draft without `tag_name` can replace its tag with `untagged-…`; publishing it then creates a tag with that name at the default branch.

## Decision

- Read stdio from the raw standard input stream with a UTF-8 decoder without BOM detection. A line that is not valid JSON returns JSON-RPC `-32700`, and a non-object or method-less request returns `-32600`; the bridge keeps serving later lines. Oversized lines return `-32600` instead of ending the bridge.
- Every release PATCH sends `tag_name`: creation publishing and `github_release_publish` send the requested tag, and `github_release_update` without `tag_name` sends the release's current tag unless that tag is already `untagged-…`.
- After creating a draft, compare its tag with the requested tag and retag it once. If GitHub still reports another tag after a retag or publish, return `release_tag_mismatch` instead of success.
- `github_release_update` accepts `tag_name` to reattach an existing release. The tag must satisfy the repository tag policy and already exist on GitHub, so Githubie never lets GitHub create a tag implicitly.
- Release creation retries look up an existing draft through the release list; asset upload refreshes the release by ID.

## Alternatives

- Set `Console.InputEncoding`: changes process-wide console state and still depends on the console host; reading the stream directly is deterministic.
- Delete and recreate a mistagged release: briefly removes a published release and can repeat the same failure.
- Allow retagging to a missing tag with `target_commitish`: bypasses the main-HEAD tag creation rule enforced by `github_tag_create`.
