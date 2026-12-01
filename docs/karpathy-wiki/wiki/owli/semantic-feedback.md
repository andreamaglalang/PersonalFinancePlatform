# OWLI semantic feedback presentation

> Sources: Project owner semantic color requirements and local correction, 2026-12-01
> Raw: [Correction evidence](../../raw/owli/2026-12-01-semantic-feedback.md)
> Updated: 2026-12-01

## Presentation contract

Confirmed success is green (`#DCFCE7` / `#166534`); error red (`#FEE2E2` /
`#991B1B`); warning amber (`#FEF3C7` / `#92400E`); information blue (`#DBEAFE` /
`#1E40AF`). Both themes use readable foreground/background pairs. Purple remains
OWLI's brand/action/navigation color. Text, live regions and decorative icons
supplement color.

MVC centralizes this in `PersonalFinance.AdminMvc/wwwroot/css/feedback.css`, loaded
after existing styles; `ViewModels/FeedbackPresentation.cs` owns event/read-action
severity. Android uses `ui/components/FeedbackPresentation.kt` and
`FeedbackMessage.kt`. Classify from typed results/state, never message substring
guesses, read/unread state or a dialog's closed/finished flag.

## Outcome boundaries

Pending offline sync is informational; confirmed sync is success. Uncertain payment,
contribution, password or delivery outcomes are not green. A protected deletion or
optimistic conflict remains a warning/error as appropriate. Failed Inbox actions
must not inherit a success notice style.

Goal milestones/completion, recorded bill payment and confirmed password changes
are success events. Bill reminders and budget alerts remain warnings, overdue bills
urgent/error, monthly summaries and unknown types information. Existing type icons,
unread labels and delivery/dedup behavior remain intact.

## Verification and activation limits

See the dated raw evidence for executed counts. JVM/compiled Razor tests do not
certify physical screen appearance, spoken accessibility or a same-key Room-preserving
phone upgrade. A prepared APK is not installed. A reviewed correction branch does
not change the already running MVC; coordinate the source switch/rebuild/restart.
The API needs no restart for this UI-only correction.
