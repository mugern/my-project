using Application.Requests;
using AutoSalon.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace AutoSalon.Web.Controllers;

[ApiController]
[Route("api/vehicles/{id:int}/requests")]
public sealed class PurchaseRequestsApiController(IPurchaseRequestSubmissionService submissions) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<PurchaseRequestCreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseRequestCreatedResponse>> Create(
        int id,
        [FromBody] PurchaseRequestInput input,
        CancellationToken cancellationToken)
    {
        var result = await submissions.SubmitAsync(id, input.CustomerName.Trim(), RussianPhone.Normalize(input.CustomerPhone)!, cancellationToken);
        return result.Status switch
        {
            PurchaseRequestSubmissionStatus.Created => StatusCode(StatusCodes.Status201Created, new PurchaseRequestCreatedResponse(result.RequestId!.Value)),
            PurchaseRequestSubmissionStatus.VehicleNotFound => NotFound(),
            PurchaseRequestSubmissionStatus.VehicleUnavailable => Conflict(new { message = "Автомобиль больше не доступен для заявки." }),
            PurchaseRequestSubmissionStatus.ConcurrencyConflict => Conflict(new { message = "Автомобиль одновременно изменён. Обновите страницу и повторите попытку." }),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
