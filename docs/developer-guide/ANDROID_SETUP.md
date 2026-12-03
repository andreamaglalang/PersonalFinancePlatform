# Android setup

Open android/ in Android Studio. The included wrapper uses Gradle 9.1.0; compile/target SDK are 36, minimum SDK 26, Build Tools 36.0.0, and Java target 17. Dependency versions are declared in android/gradle/libs.versions.toml.

Select Java 17 and the installed SDK, or set JAVA_HOME and ANDROID_HOME. Android Studio's local.properties is ignored and must stay private.

From android/:

```sh
./gradlew assembleDebug testDebugUnitTest testReleaseUnitTest lintDebug lintRelease compileDebugAndroidTestKotlin --no-daemon
```

Use gradlew.bat on Windows. Compilation of instrumentation sources does not execute them. See [verification](VERIFICATION.md) for device and release checks.

Follow [developer setup](../DEVELOPER_SETUP.md) for the live API origin, adb reverse and localhost-only debug certificate trust. Do not disable hostname/TLS verification. Debug trust is not included in production policy. Mock Demo uses synthetic data and does not establish live synchronization acceptance.

The application ID remains com.elect3.mobdev.personalfinance. Room schema four has explicit upgrades; no destructive fallback. Preserve existing app data and pending writes. Install updates only with compatible signing/version identity; do not uninstall a data-bearing app to bypass an install failure.

[Deployment](../../deployment/README.md) covers release endpoint, increasing version code and signing-key custody. Local release assembly alone is not a production-signed artifact. [Known limitations](KNOWN_ISSUES.md) distinguish offline creation/retry from unsupported full offline editing and closed-app synchronization.
