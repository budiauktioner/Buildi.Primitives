namespace Buildi.Primitives.SampleData.Vehicle;

/// <summary>
/// Valid <see cref="Primitives.Vehicle.VehicleMake"/> values for publicly known makes, written as they appear
/// in the vehicle register.
/// </summary>
public static class VehicleMakeSampleData
{
    /// <summary><c>VOLVO</c> → <c>Volvo</c>.</summary>
    public static Primitives.Vehicle.VehicleMake Volvo { get; } = Primitives.Vehicle.VehicleMake.Parse("VOLVO");

    /// <summary><c>SCANIA</c> → <c>Scania</c>.</summary>
    public static Primitives.Vehicle.VehicleMake Scania { get; } = Primitives.Vehicle.VehicleMake.Parse("SCANIA");

    /// <summary><c>MERCEDES-BENZ</c> → <c>Mercedes-Benz</c>.</summary>
    public static Primitives.Vehicle.VehicleMake MercedesBenz { get; } = Primitives.Vehicle.VehicleMake.Parse("MERCEDES-BENZ");

    /// <summary><c>BMW</c>, an acronym make that stays upper case.</summary>
    public static Primitives.Vehicle.VehicleMake Bmw { get; } = Primitives.Vehicle.VehicleMake.Parse("BMW");

    public static IReadOnlyList<Primitives.Vehicle.VehicleMake> All { get; } =
        [Volvo, Scania, MercedesBenz, Bmw];
}
