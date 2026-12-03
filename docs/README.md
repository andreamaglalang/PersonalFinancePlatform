# OWLI documentation

Use these current guides for the final stable submission on `main`, the default GitHub branch. `dev` remains the development/integration branch and is synchronized with `main` for this release. Dated reports describe their own snapshots and do not override current source or fresh verification.

| Topic | Guide |
| --- | --- |
| Prerequisites, private settings, HTTPS and startup | [Developer setup](DEVELOPER_SETUP.md) |
| Component boundaries | [Architecture](developer-guide/ARCHITECTURE.md) |
| MOBDEV / ELECT3 coverage | [Requirements](developer-guide/REQUIREMENTS_STATUS.md) |
| Source, evidence and remaining limits | [Final handoff](FINAL_HANDOFF.md) |
| Closeout changes and verification | [Submission closeout](audits/SUBMISSION_CLOSEOUT.md) |
| Builds and regression checks | [Verification](developer-guide/VERIFICATION.md) |
| API/client behavior | [Backend integration](backend-integration.md) |
| Database safety | [Database setup](developer-guide/DATABASE_SETUP.md) |
| Android / MVC | [Android setup](developer-guide/ANDROID_SETUP.md), [MVC setup](developer-guide/MVC_SETUP.md) |
| Categories and coordinated upgrades | [Category customization](CATEGORY_CUSTOMIZATION.md) |
| Notifications | [Behavior](NOTIFICATIONS.md), [testing](NOTIFICATION_TESTING.md) |
| Independent worker | [Worker configuration](worker-config/README.md) |
| Production, signing and rollback | [Deployment](../deployment/README.md) |
| Contribution process | [Git workflow](DEVELOPMENT_WORKFLOW.md) |

[Academic traceability](audits/OWLI_Academic_Traceability.md), [E2E acceptance](audits/OWLI_E2E_Acceptance.md), [Phase 9 corrections](PHASE9_CORRECTIONS.md), and [local verification](runtime/LOCAL_SETUP_VERIFICATION.md) retain dated evidence. Their test counts are not fresh results for a later commit.

The [original handoff](handoff/README.md), earlier phase reports, plans and internal development records are preserved for provenance. They are not current startup instructions. No private configurations, operational exports or unreviewed local artifacts belong in the submission.
