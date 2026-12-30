namespace SalonApp.Core.Enums;

public enum UserRole
{
    Admin,
    Staff,
    Customer
}

public enum AppointmentStatus
{
    Pending,
    InProgress,
    Completed,
    Cancelled,
    NoShow
}

public enum PaymentMethod
{
    Cash,
    Card,
    Transfer
}

public enum StockMovementType
{
    Purchase,
    Sale,
    SalonUsage,
    Adjustment
}
