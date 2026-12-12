# Use versioned MessagePack saves with zstd compression

Harbor Recovery writes a four-byte `SVRN` signature, a one-byte version, a SHA-256 checksum of the compressed payload, and a zstd frame containing MessagePack. Version 1 stores the scenario ID, seed, pending tax policy, and list of resolved tax policies. Replaying at most twelve turns restores the calendar, budget, debt, and monthly report from validated choices.

Version 2 uses the same payload layout and identifies campaigns that use the sector economy. Version 3 adds group approval and the election using the same layout. Version 4 adds bilateral trade. The pending decision and each resolved decision now store a pair of tax and tariff choices. Versions 1–3 keep their original layout and rules when resumed and re-saved. Each version is bound to its scenario data and simulation rules. Before longer campaigns, benchmark storing world snapshots against replay and measure the full-world mobile save targets.

Version 5 stores a materialized world snapshot in a fifth MessagePack field and retains the ordered decision history. The field contains source-generated UTF-8 JSON for the calendar, stable country and province IDs, and the active country’s budget, economy, politics, and trade state. The core checks the saved scenario, entity relationships, calendar, and system references before publishing the restored world. The seeded demand stream resumes from the restored month index. Versions 1–4 retain their original decision-replay layouts and rules.

Version 6 keeps the snapshot layout and opens the expanded roster of 12 Lydoran provinces and 20 AI countries. The saved world records each AI country’s output, debt, inflation, and last policy. The version 5 reader retains the three-province roster and its rules. Versions 1–4 continue to replay their original decisions.

Version 7 stores the conflict theater as part of the player country's snapshot and stores the queued theater order as the third field of each decision. Saves from versions 1–6 retain their original decision shapes and run with their original systems.

Version 8 adds the event inbox, cooldowns, scheduled effects, and dated newspaper records to the saved world. Its decision tuples store the event instance and option when a response is queued. Versions 1–7 retain their previous layouts and rules.

Version 13 uses the existing snapshot and decision layout. This rules version applies the authored seasonal capacity adjustments to new campaigns. Version 12 and earlier continue without those adjustments. The settled capacity stays in the saved sector snapshot, and the original rules determine future months.

Version 14 adds temporary seasonal demand under the same layout. Its resolver removes the previous month's seasonal factor from saved sector demand before applying the next month's growth and seasonal factor. Version 13 retains seasonal capacity with its original demand model.

Version 15 adds the political capital reserve and the last turn's capital spent, capital recovered, and administrative capacity used to the world snapshot. The decision tuple stays the same. The reader checks the saved resources against the resolved decisions and the last month's approval, then checks the pending decision against the available budget. The governance rules and costs come from the versioned Harbor Recovery balance data. Versions 1–14 keep their original decision rules.

Version 16 saves the outstanding program schedule in the world snapshot. Entries use the first day of a campaign month and the stable policy ID. The reader validates the date range, order, and program IDs. A checkpoint can preserve a booking that has become unaffordable so the player can revise the plan after loading. Resolved decisions record the program that actually ran, so replay can restore results after a booking has been consumed. Earlier campaigns retain their original decision rules.

Version 17 appends a ministerial order tuple to each decision. The three positions correspond to Finance, Industry, and Public Services. Each position stores a task ID or zero for an unassigned minister. The settled report stores the executed orders and their combined net spending. The reader validates those values against the resolved history and the versioned cabinet catalog. Versions 1–16 retain their original layouts and rules.

Version 18 stores outstanding diplomatic bookings in the world snapshot. The reader validates their month, action, partner, and agreement. The decision tuple is unchanged. Resolved decisions record the diplomatic order that ran, including orders from consumed bookings. A checkpoint can preserve a blocked booking for the player to revise after loading. Versions 1–17 retain their original rules.

Version 19 stores dated West Ridge bookings in the world snapshot. A ninth decision field records a consumed booking's date and order for deterministic replay. The conflict report records whether the booked order ran before settlement. The reader checks the schedule window and compares the settled outcome with the replay. Versions 1–18 retain their original rules.

Version 20 inserts a campaign settings pair after the seed in the MessagePack payload. The pair records campaign length and difficulty. The reader validates both values and the resulting calendar. Replay runs under those settings. Versions 1–19 retain their original layouts and use the twelve-month calendar and Normal difficulty.

Version 21 adds a challenge setting to the campaign settings tuple. The objective report is derived from the opening position, settled metric history, and confirmed government transition. Earlier campaigns retain their original settings and reports.

Version 22 recognizes The Debt Trap's scenario ID in the existing scenario field. It loads that scenario's opening budget and objectives before validating the world or replaying decisions. Earlier versions continue to accept Harbor Recovery.

Version 23 assigns a versioned economic priority to each foreign government. The priority changes when the country chooses deficit reduction or inflation control. It is derived from country ID and rules version when loading. The existing world and decision fields retain their layout. Versions 1–22 use the original shared thresholds.

Version 24 adds The Green Transition to the existing scenario ID field. The reader selects the scenario before applying the saved world and the campaign calendar. Earlier saves retain their original scenario rules.

Version 25 charges monthly debt service in The Debt Trap. The report stores a nonzero interest charge, and the reader checks it against the opening debt reconstructed from decisions. The Debt Trap saves from versions 22–24 retain their earlier fiscal rules.

Version 26 applies a debt risk premium in The Debt Trap. The monthly report stores the opening debt ratio, premium threshold, base rate, and premium. The reader reconstructs the opening fiscal position, then verifies the quote and interest charge. Version 25 continues to charge a fixed annual rate of 4.8%.

Version 27 applies income tax compliance in The Debt Trap. The monthly report stores the assessment, collection rate, and amount collected. The reader checks them against opening approval, the resolved tax policy, and settled output. Earlier versions still collect the full assessed amount.

Version 28 adds the borrowing limit and any debt write-down to The Debt Trap’s monthly report. The reader reconstructs opening debt and output, checks the financing result, and reconciles closing debt with the settled budget and the write-down. The existing decision tuple remains in use. Version 27 saves continue with their original financing rules.

Version 29 adds a tenth decision field for the central bank stance. The Green Transition stores the opening and announced rates and their demand effects in its monthly report. The reader checks them against the previous announcement and settled stance. Version 28 and earlier retain their original decision tuples and price and demand rules.

Version 30 records bank deposits, loans, and lending restrictions in The Green Transition’s monthly report. The reader reconstructs the balances from opening deposits, loans, and the policy rate. The decision tuple stays the same. Earlier saves retain their original monetary transmission.

Version 31 records opening stock, inputs used, new stock, and any bottleneck for each sector in The Green Transition. The reader reconstructs the settled production from replay and checks the saved sectors against it. Earlier saves retain their original production rules.

Version 32 records sector wage levels, aggregate real wages, and the core consumer price index in The Green Transition. The report also stores the demand effect from the preceding month’s purchasing power. Loading validates the wage, price, and demand records against the replay. The decision tuple stays the same.

Version 33 stores restored capacity in The Green Transition’s sector snapshots. The replay checks how much earlier work carried over after depreciation and any new investment. The decision tuple stays the same. Earlier campaigns apply the original monthly program effects.

Version 34 stores The Green Transition’s labor-force participation, working-age population, and labor-force size. The replay checks participation against the previous month, the selected program, and settled unemployment. Earlier versions keep the fixed labor force.

Version 35 records how much of each trade flow and industrial inventory came from imported inputs. The reader verifies the saved trade and production records against replay. Earlier versions retain their original import markets.

Version 36 records bank equity, retained earnings, loan losses, and the regulatory lending constraint. The reader reconstructs them from opening balances, unemployment, and the policy rate. Earlier campaigns keep their original banking rules.

Version 37 stores qualified workers and the amount of output they can support. Replay checks the next month’s skills pool against settled training and attrition. Earlier versions keep the original labor allocation.

Version 38 saves extraction reserves with the opening reserve, amount mined, and whether reserves constrained output. Replay checks exhaustion and settled extraction. Earlier versions retain their original extraction rules.

Version 39 stores wind and thermal generation, the grid limit, and the opening and closing fuel balance for The Green Transition. Replay also checks reserved extraction and fuel imports against settled trade and production. Earlier versions continue to use their original utility model.

Version 40 records emissions from dispatched thermal generation and settled manufacturing and agricultural output. Replay checks the three sources and reconstructs emissions history. Earlier versions continue without emissions readings.

Version 41 records the agricultural reservoir’s opening stock, recharge, spill, water use, and output limit. Replay reconciles the closing stock with farm production and the funded conservation policy. Earlier versions continue without the reservoir constraint.

Version 42 records the opening air pollution stock, dispersion, emissions sources, and farm and factory exposure. Replay checks how settled production changes the closing stock. Earlier campaigns continue without local air pollution.

Version 43 records cultivable land, conversion for construction, marketable yield, and the resulting farm output limit. Replay checks the saved land balance against the preceding month’s construction and the settled farm constraints. Earlier versions retain their original land rules.

Version 44 tracks rainfall anomalies on the settled water report. Replay checks the scripted dry spell and recovery against the campaign calendar and verifies the resulting reservoir balance. Earlier versions continue with normal seasonal recharge.

Version 45 records installed water conservation available in the following month. Replay checks the savings against the funded program and wear, and retains byte-stable resumed saves. Earlier versions apply meter replacement to the current month only.

Version 46 applies the grid fuel priority when Winter fuel landing slots is funded. Replay checks how the decision reallocates imports between fuel and industrial stock. It uses the existing decision tuple and trade records.

Version 47 includes drought and rainfall recovery stories in the Lydora Herald. The stories report settled recharge and food coverage and use the existing newspaper entries. Earlier saves continue without the weather stories.

Version 48 records available solar capacity and dispatched solar output. Replay checks wind, solar, thermal generation, and fuel use against the settled grid and trade. Earlier saves keep the original wind and thermal mix.

Version 49 records available hydro capacity and dispatched hydro output. Replay derives river flow from the recharge used by the agricultural reservoir and checks the resulting generation and fuel use. The weather outlook projects dry and wet hydro capacity from those same rules.

Version 50 records the wind availability share during the late-season lull. Replay checks the capacity loss, the resulting fuel and output conditions, and the end of the shock. Earlier versions continue with normal seasonal wind.

Version 51 records the effect of utility reserve responses in the power report. Replay uses the accepted event choice to check temporary thermal capacity and utility demand. Demand savings end when the agreement expires.

Version 52 records solar capacity funded through the Solar installation grants program. Replay checks the grants spending, cumulative capacity, and following month’s dispatch against the saved decisions. Earlier versions retain their original program catalog.

Version 53 records the emissions limit when the thermal standard is funded. Replay checks that dispatch respects the cap and rebuilds emissions and fuel use from the settled decision. The existing policy decision field is unchanged.

Version 54 records the opening grid battery charge, wind sent to storage, conversion losses, and electricity returned to the grid. Replay checks each flow against the funded charging order and the shortfall left after generation.

Version 55 records the opening grain reserve, surplus purchases, releases, and spoilage. Replay checks the closing stock and its effect on domestic grain supply and imports. Earlier campaigns retain their existing market rules.

Version 56 includes newspaper stories when grid batteries or grain reserves supply a shortfall. They use the existing edition format and preserve the quantity released and remaining in the saved edition.

Version 57 gives the existing Grid maintenance crews program a carryover bonus. Replay uses capacity investment balance version 2, which includes the new project and retains the existing wear rate and bonus cap. Earlier campaigns keep balance version 1.

Version 58 adds the Drip irrigation grants program. Replay uses water efficiency balance version 2, which applies the new grant to following-month agricultural water savings and forecasts. It uses the existing saved conservation balance.

Version 59 adds emissions intensity and the agricultural reservoir buffer to The Green Transition's Sustainability score. The reader derives these from the settled history under the saved campaign rules. Older campaigns continue to use fiscal Sustainability. The snapshot and decision layout are unchanged.
