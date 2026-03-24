using MerchantPortal.API.DTOs;
using MerchantPortal.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace MerchantPortal.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/transactions")]
    public class TransactionController : ControllerBase
    {
        private readonly ApiCallRepository _repository;

        public TransactionController(ApiCallRepository repository)
        {
            _repository = repository;
        }

        // GET /api/transactions?pageNumber=1&pageSize=20&channel=...
        [HttpGet]
        public IActionResult GetTransactions([FromQuery] TransactionFilterDto filter)
        {
            var (items, totalCount) = _repository.GetTransactions(filter);
            return Ok(new PagedResult<TransactionDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / filter.PageSize)
            });
        }

        // GET /api/transactions/stats?dateFrom=&dateTo=&channel=
        [HttpGet("stats")]
        public IActionResult GetStats([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo, [FromQuery] string? channel)
        {
            return Ok(_repository.GetDashboardStats(dateFrom, dateTo, channel));
        }

        // GET /api/transactions/channels
        [HttpGet("channels")]
        public IActionResult GetChannels() => Ok(_repository.GetDistinctChannels());

        // GET /api/transactions/endpoints
        [HttpGet("endpoints")]
        public IActionResult GetEndpoints() => Ok(_repository.GetDistinctEndpoints());

        // GET /api/transactions/services
        [HttpGet("services")]
        public IActionResult GetServices() => Ok(_repository.GetDistinctAPIServices());

        // GET /api/transactions/export
        [HttpGet("export")]
        public IActionResult Export([FromQuery] TransactionFilterDto filter)
        {
            filter.PageNumber = 1;
            filter.PageSize = 10_000;

            var (items, _) = _repository.GetTransactions(filter);

            var csv = new StringBuilder();
            csv.AppendLine("Id,Channel,EndPoint,RequestDate,ResponseCode,Amount,SourceAccountId,DestinationAccountId,Currency,Remarks,ChannelReference,ResponseTimeMs,IsSuccess");

            foreach (var item in items)
            {
                csv.AppendLine(string.Join(",",
                    item.Id,
                    Escape(item.Channel),
                    Escape(item.EndPoint),
                    item.RequestDate?.ToString("yyyy-MM-dd HH:mm:ss"),
                    item.ResponseCode,
                    item.Amount,
                    Escape(item.SourceAccountId),
                    Escape(item.DestinationAccountId),
                    Escape(item.Currency),
                    Escape(item.Remarks),
                    Escape(item.ChannelReference),
                    item.ResponseTimeMs,
                    item.IsSuccess
                ));
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"transactions_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }

        // GET /api/transactions/{id}
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var result = _repository.GetTransactionById(id);
            return result == null ? NotFound() : Ok(result);
        }

        private static string Escape(string? value)
        {
            if (value == null) return string.Empty;
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
                return $"\"{value.Replace("\"", "\"\"")}\"";
            return value;
        }
    }
}