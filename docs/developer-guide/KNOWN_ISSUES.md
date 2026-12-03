# Known limitations and operational checks

Current evidence is in [final handoff](../FINAL_HANDOFF.md) and [submission closeout](../audits/SUBMISSION_CLOSEOUT.md). Old placeholder/migration blockers in original handoff records are superseded by integrated source.

- Administrator budgets/reports are own-account scoped; cross-user administration remains decision D6.
- MVC sessions are in process and are lost on restart. Expired mutation challenges now return through login to the landing page without replay.
- Android needs an online category load for a cold cache. Offline support covers creation/retry and history, not full offline edit/delete or closed-app synchronization.
- Remote deletion cache reconciliation retains its documented limits; clients may need refresh.
- Notifications refresh through clients; there is no push, email or SMS.
- Android debug trust is machine-specific and localhost-only; production uses normal public HTTPS.
- Release signing/endpoint custody, same-key upgrades, backup/restore rehearsal, target migrations and production smoke tests remain operational checks.
- Broad physical-device, tablet and spoken screen-reader coverage are not established by builds/JVM tests.
- Existing input-policy differences are recorded in the [input audit](../audits/OWLI_Input_Validation_Audit.md).

Use disposable targets for mutation tests. Do not reset existing databases, weaken guards, change private settings or activate a worker to clear a verification failure. Follow [deployment safety procedures](../../deployment/README.md).
