using Npgsql;

namespace RoomBooking.Features.Bookings;

// The rejection of an overlapping booking by the database, for a request that arrived at the same time as another.
internal static class BookingOverlap
{
    // Created by the AddBookingNoOverlapConstraint migration.
    private const string NoOverlapConstraint = "EX_Bookings_RoomId_Period";

    // PostgreSQL rejects the write with an exclusion violation once the other one is committed, or with a deadlock while both are in
    // progress. EF Core wraps the deadlock, a transient error, in an InvalidOperationException, hence the innermost exception.
    public static bool IsRejectedByDatabase(Exception exception) =>
        exception.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.DeadlockDetected }
            or PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation, ConstraintName: NoOverlapConstraint };
}
