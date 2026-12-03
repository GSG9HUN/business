# Messaging

Delivers Discord response embeds and contains non-cancellation delivery failures through the established bounded plain-text fallback.

## Overview

- Observe the supplied cancellation token before delivery and during supported waits.
- Log embed failures using `ILogger<ResponseBuilder>` and retain the operation name.
- Fall back to the description, or the title when the description is blank; skip an empty fallback.
- Add the existing localized warning/error prefix for the matching response operation and truncate text to 2000 characters.

## Response Delivery

### DiscordResponseSender

**Purpose:** Owns transport failure handling independently of result selection and embed rendering.

**Methods:**

```csharp
public async Task SafeRespondAsync(
    IDiscordMessage message,
    DiscordEmbed embed,
    string operation,
    CancellationToken cancellationToken
)
```

`SafeRespondAsync` sends an embed, propagates caller cancellation and contains the existing non-cancellation failures. Plain-text failure is logged with the existing `.Fallback` operation suffix.

**Validation Checks:** Source-body parity covers both delivery overloads, prefix formatting, cancellation filters and empty-fallback behavior. A Discord wrapper that completes its own fallback does not cause a second message.

---

## Related Components

- `../Embeds/DiscordEmbedFactory.cs` - produces the bounded embed and warning palette used in fallback classification.
- `../Results/DiscordResultPresenter.cs` - supplies stable operation names and formatted outcomes.
- `../../Logging/` - retains existing structured response-delivery logging.
