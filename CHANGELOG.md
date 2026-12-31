# Changelog

## [Unreleased]

## [1.0.0] - 2026-12-31

- First stable release for IL2CPP and Mono. SamsonAI answers new customer texts, makes an optional counteroffer and schedules deals using your preferred location, time and booking limit.
- Upgrading from 1.0.0-alpha.1 keeps your saved preferences. Gameplay is unchanged.

## [1.0.0-alpha.1] - 2026-12-31

- Start the 1.0.0 alpha series with the same gameplay and save settings as 0.1.0-alpha.5.

## [0.1.0-alpha.5] - 2026-12-31

- Removed the Personality and Professional styles. Scheduled notifications now always show just the customer, payment, location and time. Existing saves keep their alert settings.

## [0.1.0-alpha.4] - 2026-12-31

- Wait for the host to receive its copy of a new offer before answering. This prevents a late copy from restoring rejected terms, suppressing SamsonAI's result or causing another expiry message.
- Debug logging now confirms activation and records host delivery, offer expiry and the notification call.

## [0.1.0-alpha.3] - 2026-12-31

- SamsonAI now detects counteroffer rejections when the reply arrives, even if the game has already cleared the offer. With **Customer alerts** off and **Rejected counters** on, only SamsonAI announces the decline. The customer's text stays in Messages.

## [0.1.0-alpha.2] - 2026-12-31

- SamsonAI now waits for the scheduling prompt after a customer accepts a counteroffer and answers with the chosen time. You can watch in Messages. Choosing a reply yourself takes over the deal.
- Customer pop-ups for automated requests and counteroffer replies are off by default. The texts stay in Messages. Turn on **Customer alerts** in SamsonAI to restore the pop-ups.
- Updated the mod author credit to Voidmoose.

## [0.1.0-alpha.1] - 2026-12-31

- Set a meeting point, time window and fallback in a new SamsonAI phone app. Each save starts with automation paused.
- Accept new ordinary orders at the offered price or try one percentage counteroffer using the customer's usual rules.
- Choose which scheduling, rejection and manual review alerts to receive and how much personality to hear.
