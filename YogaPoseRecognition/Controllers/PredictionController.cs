using Microsoft.AspNetCore.Mvc;

namespace YogaPoseRecognition.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PredictionController : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Predict(IFormFile image)
        {
            if (image == null || image.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Фотографію не вибрано."
                });
            }

            string[] allowedExtensions =
            {
                ".jpg",
                ".jpeg",
                ".png"
            };

            string extension = Path
                .GetExtension(image.FileName)
                .ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest(new
                {
                    message = "Дозволені лише JPG, JPEG або PNG."
                });
            }

            const long maxFileSize = 10 * 1024 * 1024;

            if (image.Length > maxFileSize)
            {
                return BadRequest(new
                {
                    message = "Максимальний розмір фотографії — 10 МБ."
                });
            }

            try
            {
                using MemoryStream memoryStream = new();

                await image.CopyToAsync(memoryStream);

                YogaPoseModel.ModelInput input = new()
                {
                    ImageSource = memoryStream.ToArray()
                };

                var predictions = YogaPoseModel
           .PredictAllLabels(input)
           .Take(5)
           .Select(result => new
           {
               label = result.Key,
               confidence = result.Value
           })
           .ToList();

                var bestPrediction = predictions.FirstOrDefault();

                return Ok(new
                {
                    predictedLabel = bestPrediction?.label ?? "Невідома поза",
                    confidence = bestPrediction?.confidence ?? 0,
                    predictions
                });
            }
            catch (Exception exception)
            {
                Exception realException = exception;

                while (realException.InnerException != null)
                {
                    realException = realException.InnerException;
                }

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "Не вдалося розпізнати позу.",
                        error = realException.Message,
                        exceptionType = realException.GetType().FullName
                    });
            }
        }
    }
}