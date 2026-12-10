# Harbor Recovery offline playtest

This packet covers S18. Use participant codes P01–P10 in the results. Keep contact details, consent records, and recordings outside the repository.

## Invitation draft

> We’re looking for ten people outside the development team to try Harbor Recovery, a strategy game about running a fictional country. The session takes 45 minutes on Android. You’ll make decisions about money, trade, and a local dispute, then tell us what you understood and whether you’d play another turn. No strategy game experience is required. Five sessions will be observed with your consent. Recording is optional, and you can stop at any time.

## Setup

1. Use a mid-range ARM64 Android phone for the physical gate. Record the APK commit, Android version, device model, and session code. Install the signed debug APK linked from the matching Android workflow run.
2. Start with a fresh campaign. Enable airplane mode after installation, verify Wi-Fi is off, then launch the app. Leave the phone offline for the session.
3. Offer the tutorial as the game presents it. Observe five sessions with permission to take notes. Ask each observed player to think aloud and avoid explaining outcomes until after they answer the comprehension questions.
4. Start the 45-minute clock at the opening screen. Record when each milestone occurs, whether help was required, and any crash, stall, or lost decision. A session continues through 45 minutes even if the handover happens earlier. Players can review the archive and recover a checkpoint during remaining time.

## Session route

The route gives the moderator a way to check the slice. Let participants choose their own policies and responses. If they need help progressing, say where the relevant screen is and record the prompt.

| Time | Player task | Record |
|---|---|---|
| 0–10 min | Explore Lydora and make the first tax or spending choice. | Which choice they make and what they expect it to change. |
| 10–18 min | Handle a council or port briefing. Inspect its cost and any later follow-up. | Whether they distinguish queued, immediate, and delayed effects. |
| 18–28 min | Reach April's West Ridge dispute. Review supply and use a settlement route. | Whether the dispute settles and whether the route is understood. |
| 28–37 min | Advance to the October campaign. Try one campaign action, then save and resume offline. | If the same month and queued action return. |
| 37–45 min | Reach December, read seat totals, and confirm a government. | Whether the player can identify who takes office and why. |

## Comprehension and willingness to continue

Ask these without showing the expected answers. Record the player's words and score each answer independently as understood, partial, or unclear.

| Chain | Ask | Count as understood when |
|---|---|---|
| Tax or program → economy → budget | What caused the budget or output to move? Where would you check? | The player names their action, correctly links at least one actual consequence, and points to a report, Budget, or Why? as evidence. |
| Event choice → timing → follow-up | What happened because of your briefing choice, and when? | The player identifies the chosen response and distinguishes its immediate effect from the later outcome shown in the Herald or Inbox. |
| Campaign or governing record → seats → government | What decided who could govern after the election? | The player connects the vote to seat counts and explains how the selected result met a majority or led to a caretaker arrangement. |

Ask all ten participants this exact question after the session. **Would you choose to keep playing for another turn if more of the campaign were available?** Record Yes, No, or Unsure. Count Yes only toward the target of 7 out of 10. Also ask for one confusing moment, one satisfying moment, and anything that prevented play.

## Evidence and triage

| Gate | Target | Evidence |
|---|---|---|
| Physical offline session | At least 45 minutes, with West Ridge settled and government confirmed | Android model and version, start and end times, offline state, outcome, and build commit |
| External participants | Ten people outside the development team | Ten participant codes with completed feedback |
| Observations | Five sessions | Dated moderator notes with milestones, interventions, and understanding scores |
| Cause and effect | Report how many participants understood each of the three chains, with supporting observations | Per-chain scores and representative anonymous evidence |
| Willingness to continue | At least seven Yes answers out of ten | Yes, No, and Unsure totals |
| Top issues | Address the ten highest-priority issues, or all issues if fewer than ten are found | Rank by severity and frequency, record a reproduction, link the fix, and record a retest |

For each issue, record the build, participant codes, screen, observed behavior, expected behavior, and severity. Prioritize lost progress, crashes, blocked turns, and misleading outcomes ahead of preference changes. Attach verification when a fix ships. Keep S18 open until the evidence and retests are recorded.

## Automated rehearsal

The Android workflow accepts `offline_session=true`. It runs a separate fixture under airplane mode with Wi-Fi and cellular data disabled. The fixture holds the session open for 45 minutes, plays twelve paced turns, exercises a delayed event, settles West Ridge, restores a checkpoint, and confirms the elected government. Its artifact records elapsed time and turn timing. The standard build and smoke paths still run independently.

The desktop and standard Android checks use build `d0fd95e`. The paced Android run uses build `c4113ce`.

| Check | Evidence |
|---|---|
| Desktop | 63 core tests, dashboard smoke test, and accelerated twelve-turn rehearsal passed. [Verify run](https://github.com/hassanraza-ai/country_sim/actions/runs/48536866109) |
| Standard Android | The API 35 emulator passed launch, recovery, and election checks. Use the signed `sovereign-android-debug` APK from this run for the physical session. [Android run and APK](https://github.com/hassanraza-ai/country_sim/actions/runs/48537186881) |
| Paced offline Android | The API 35 emulator ran offline for 2,700.10 seconds and recorded all twelve turns. The slowest turn took 238.67 ms. West Ridge settled and the elected government took office. [Paced run](https://github.com/hassanraza-ai/country_sim/actions/runs/48545474128) · [Turn timings](https://github.com/hassanraza-ai/country_sim/actions/runs/48545474128/artifacts/16409053608) |

The emulator run supplies technical evidence. The physical session, observations, and participant responses are collected through the protocol above.
