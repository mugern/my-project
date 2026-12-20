using System.ComponentModel.DataAnnotations;
using Domain;

namespace AutoSalon.Web.Models;

public abstract class VehicleSpecificationInput : IValidatableObject
{
    [Required(ErrorMessage = "Выберите тип силовой установки")]
    [Display(Name = "Силовая установка")]
    public PowertrainType? Powertrain { get; set; }

    [Required(ErrorMessage = "Выберите привод")]
    [Display(Name = "Привод")]
    public DrivetrainType? Drive { get; set; }

    [Required(ErrorMessage = "Выберите коробку передач")]
    [Display(Name = "Коробка передач")]
    public TransmissionType? Transmission { get; set; }

    [Range(50, 30000, ErrorMessage = "Объём должен быть от 50 до 30 000 см³")]
    [Display(Name = "Объём ДВС, см³")]
    public int? EngineDisplacementCc { get; set; }

    [Required(ErrorMessage = "Укажите мощность в л. с.")]
    [Range(1, VehicleSpecifications.MaximumHorsepower, ErrorMessage = "Мощность должна быть от 1 до 10 000 л. с.")]
    [Display(Name = "Мощность силовой установки, л. с.")]
    public int? Horsepower { get; set; }

    public VehicleSpecifications ToSpecifications() => new(
        this.Powertrain!.Value, this.Drive!.Value, this.Transmission!.Value, this.EngineDisplacementCc, this.Horsepower);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.Powertrain is null || this.Drive is null || this.Transmission is null) yield break;
        ValidationResult? error = null;
        try
        {
            this.ToSpecifications();
        }
        catch (ArgumentException exception)
        {
            var (field, message) = exception.ParamName switch
            {
                "powertrain" => (nameof(Powertrain), "Выберите тип силовой установки."),
                "drive" => (nameof(Drive), "Выберите привод."),
                "transmission" => (nameof(Transmission), "Выберите коробку передач."),
                "horsepower" => (nameof(Horsepower), "Проверьте мощность силовой установки."),
                _ => (nameof(EngineDisplacementCc), "Проверьте объём ДВС. Для ДВС и гибрида он обязателен, для электромобиля и водородного автомобиля оставьте поле пустым."),
            };
            error = new ValidationResult(message, [field]);
        }
        if (error is not null) yield return error;
    }
}
