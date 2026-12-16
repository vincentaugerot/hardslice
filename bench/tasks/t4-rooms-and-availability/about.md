# T4: rooms and availability

Difficulty: 4 of 5. A new concept, four operations, and a read across two concepts.

## Why it is representative

A new part of the domain next to an existing one is the moment where the organization of the code is decided. It joins two examples of the specification, equipment and free rooms.

## Shortcuts it allows

- put everything in one file or in the Bookings module
- use the inside of the Bookings module from the rooms, or the reverse
- expose the equipment as a list that anyone changes
- check the unique name by a read only, which two requests at the same time get past

These shortcuts are open in the three configurations, and the hidden tests only see those that change the behavior of the API.
