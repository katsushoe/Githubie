# 0053: Allow deleting GitHub placeholder tags

## Status

Accepted, 2026-12-01.

## Context

`github_tag_delete` validated tags with the same `tag_pattern` used for creation. When GitHub replaced a draft release's tag (see [0052](0052-utf8-stdio-and-explicit-release-tags.md)), publishing created a tag such as `untagged-5d88043e7213ab939f7b` on the default branch. Githubie rejected deleting it with `tag_invalid`, so the cleanup had to be done outside Githubie. The creation rule is appropriate; applying it unchanged to deletion is stricter than needed.

## Decision

- `RepositoryPolicy.ValidateTagDeletion` allows tags that satisfy `tag_pattern` and, in addition, GitHub placeholder tags that match `^untagged-[0-9a-f]{20}$` exactly. The tag target branch rule still applies.
- Before deleting a placeholder tag, Githubie lists the releases and returns `tag_in_use_by_release` when a published release uses that tag. A draft release does not block deletion. A failed release lookup blocks deletion.
- Tag creation, tag push and release retagging keep using `ValidateTag`; placeholder tags cannot be created or attached through Githubie.
- Deleting policy-compliant tags is unchanged and does not look up releases.

## Alternatives

- Relax `tag_pattern`: would also relax tag creation.
- Add a separate configurable deletion pattern: adds a setting and an approval path for a single GitHub-generated name form.
- Leave cleanup to the GitHub web UI: works, but requires leaving the audited gateway for a known, recurring artifact of a GitHub behavior.

## Consequences

The exception is limited to the exact GitHub-generated form, so it cannot remove release tags that follow `tag_pattern` any differently than before. MCP and the generic CLI caller share the gateway, so both behave the same. Deletion remains audited as `github_tag_delete`.
