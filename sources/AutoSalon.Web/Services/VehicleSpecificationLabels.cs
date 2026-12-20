using Domain;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;

namespace AutoSalon.Web.Services;

public static class VehicleSpecificationLabels
{
    public static string Powertrain(PowertrainType value) => value switch
    {
        PowertrainType.Petrol => "Бензин",
        PowertrainType.Diesel => "Дизель",
        PowertrainType.Hybrid => "Гибрид",
        PowertrainType.PlugInHybrid => "Подключаемый гибрид",
        PowertrainType.Electric => "Электрическая",
        PowertrainType.Gas => "Газ",
        PowertrainType.Hydrogen => "Водородная",
        PowertrainType.Other => "Другая",
        _ => "Не указано",
    };

    public static string Drive(DrivetrainType value) => value switch
    {
        DrivetrainType.Front => "Передний",
        DrivetrainType.Rear => "Задний",
        DrivetrainType.AllWheel => "Полный",
        DrivetrainType.Other => "Другой",
        _ => "Не указано",
    };

    public static string Transmission(TransmissionType value) => value switch
    {
        TransmissionType.Automatic => "Автомат",
        TransmissionType.Manual => "Механика",
        TransmissionType.Robot => "Робот",
        TransmissionType.Variator => "Вариатор",
        TransmissionType.SingleSpeed => "Одноступенчатый редуктор",
        TransmissionType.Other => "Другая",
        _ => "Не указано",
    };

    public static string Displacement(int? cc) => cc is null
        ? "Не указано"
        : $"{(cc.Value / 1000m).ToString("0.##", CultureInfo.GetCultureInfo("ru-RU"))} л ({cc} см³)";

    public static string Displacement(Vehicle vehicle) => vehicle.EngineDisplacementCc is null &&
        vehicle.Powertrain is PowertrainType.Electric or PowertrainType.Hydrogen
        ? "Не применяется" : Displacement(vehicle.EngineDisplacementCc);

    public static string Horsepower(int? horsepower) => horsepower is null
        ? "Не указано" : $"{horsepower.Value.ToString("N0", CultureInfo.GetCultureInfo("ru-RU"))} л. с.";

    public static IEnumerable<SelectListItem> Powertrains => Options<PowertrainType>(Powertrain);
    public static IEnumerable<SelectListItem> Drives => Options<DrivetrainType>(Drive);
    public static IEnumerable<SelectListItem> Transmissions => Options<TransmissionType>(Transmission);

    private static IEnumerable<SelectListItem> Options<T>(Func<T, string> label) where T : struct, Enum =>
        Enum.GetValues<T>().Where(value => Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0)
            .Select(value => new SelectListItem(label(value), value.ToString()));
}
