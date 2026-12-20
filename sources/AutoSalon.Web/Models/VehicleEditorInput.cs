using System.ComponentModel.DataAnnotations;

namespace AutoSalon.Web.Models;

public abstract class VehicleEditorInput : VehicleSpecificationInput
{
    [StringLength(2000, ErrorMessage = "Описание должно содержать не более 2000 символов.")]
    [Display(Name = "Описание автомобиля")]
    public string? Description { get; set; }
}
