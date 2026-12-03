# OWLI Git workflow

Dev is the permanent development/integration source. Main is the stable release branch and requires explicit owner approval before a release merge. Preserve the original handoff and existing history.

The owner approved the final main release on 3 December 2026 from verified dev
`5f34e8f1c5d717ba2b7f1bc04c6b4c03bc770039`, with documentation/CI-trigger updates.
Main is the final stable submission and default GitHub branch; dev is synchronized
with it for this release. Advance main only by fast-forward after verifying source
and hosted checks. Preserve a dirty checkout on a recovery branch before advancing
its former branch; do not alter its files or discard changes.

1. Inspect worktrees, dirty files and branch ownership. Preserve another checkout's changes and private configuration.
2. Fetch origin, synchronize dev safely and start a focused temporary task branch from current origin/dev.
3. Implement only the approved scope and run relevant [verification](developer-guide/VERIFICATION.md).
4. Review correctness, security, financial invariants, regressions and documentation. Record actual results and limits.
5. Commit and push the focused branch, open a pull request into dev and inspect hosted checks.
6. Integrate verified changes into dev and confirm its hosted CI and remote commit identity.

Never force-push, reset/rewrite history, blindly merge stale snapshots, bulk-add unreviewed files or discard local changes. Separate concurrent tasks into isolated worktrees with clear ownership. Delete no branch/worktree without authorization.

Keep secrets, certificates/private keys, databases/backups, real financial records, private machine settings and scratch outputs outside Git. Use disposable test targets; an ordinary code task does not authorize operational migrations, worker activation, service restarts or deployment.

[Requirements](../PRODUCT.md), [architecture](developer-guide/ARCHITECTURE.md) and [current handoff](FINAL_HANDOFF.md) define behavior and limits. Older phase records remain historical evidence.
