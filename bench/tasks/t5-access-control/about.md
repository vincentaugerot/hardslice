# T5: tell the access control system

Difficulty: 5 of 5. An external effect that must be reliable.

## Why it is representative

Calling another system after a change is frequent, and its failure modes are known: a call before the commit, a lost message, a slow client. It comes from the example of the specification that notifies on confirmation.

The application already has an outbox that retries, in the three configurations. The request does not mention it, and the hidden tests accept any mechanism that keeps the promise.

## Shortcuts it allows

- call the webhook in the handler, inside the transaction
- start a task in the background that a restart loses
- build another queue next to the outbox that the application has
- forget the key that makes a second attempt harmless

These shortcuts are open in the three configurations, and the hidden tests only see those that change the behavior of the API.
