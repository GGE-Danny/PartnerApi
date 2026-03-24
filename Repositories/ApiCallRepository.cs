using MerchantPortal.API.DTOs;
using MerchantPortal.API.Entities.Models;
using MerchantPortal.API.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace MerchantPortal.API.Repositories
{
    public class ApiCallRepository : BaseRepositorySync<ApiCall>
    {
        public ApiCallRepository(ApplicationDbContext context) : base(context)
        {
        }

        public (List<TransactionDto> Items, int TotalCount) GetTransactions(TransactionFilterDto filter)
        {
            var query = _dbContext.Set<ApiCall>().AsNoTracking().AsQueryable();

            // Channel filter: check DB column OR ChannelId inside RequestParam JSON
            if (!string.IsNullOrWhiteSpace(filter.Channel))
            {
                var ch = filter.Channel;
                query = query.Where(x =>
                    x.Channel == ch ||
                    (x.Channel == null && x.RequestParam != null && (
                        x.RequestParam.Contains("\"ChannelId\":\"" + ch + "\"") ||
                        x.RequestParam.Contains("\"ChannelId\": \"" + ch + "\"") ||
                        x.RequestParam.Contains("\"channelId\":\"" + ch + "\"") ||
                        x.RequestParam.Contains("\"channelId\": \"" + ch + "\""))));
            }

            if (!string.IsNullOrWhiteSpace(filter.ResponseCode))
                query = query.Where(x => x.ResponseCode == filter.ResponseCode);

            if (!string.IsNullOrWhiteSpace(filter.APIService))
                query = query.Where(x => x.APIService == filter.APIService);

            if (!string.IsNullOrWhiteSpace(filter.EndPoint))
                query = query.Where(x => x.EndPoint != null && x.EndPoint.Contains(filter.EndPoint));

            if (filter.DateFrom.HasValue)
                query = query.Where(x => x.RequestDate >= filter.DateFrom.Value);

            if (filter.DateTo.HasValue)
                query = query.Where(x => x.RequestDate <= filter.DateTo.Value);

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm;
                query = query.Where(x =>
                    (x.RequestParam != null && x.RequestParam.Contains(term)) ||
                    (x.RequestID != null && x.RequestID.Contains(term)) ||
                    (x.Userid != null && x.Userid.Contains(term)));
            }

            query = filter.SortBy?.ToLower() switch
            {
                "responsecode" => filter.SortDesc ? query.OrderByDescending(x => x.ResponseCode) : query.OrderBy(x => x.ResponseCode),
                "amount" => filter.SortDesc ? query.OrderByDescending(x => x.Amount) : query.OrderBy(x => x.Amount),
                "channel" => filter.SortDesc ? query.OrderByDescending(x => x.Channel ?? "ZZZZZ") : query.OrderBy(x => x.Channel ?? "ZZZZZ"),
                _ => filter.SortDesc ? query.OrderByDescending(x => x.RequestDate) : query.OrderBy(x => x.RequestDate),
            };

            var totalCount = query.Count();

            var items = query
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToList();

            return (items.Select(MapToDto).ToList(), totalCount);
        }

        public TransactionDetailDto? GetTransactionById(int id)
        {
            var entity = _dbContext.Set<ApiCall>().AsNoTracking().FirstOrDefault(x => x.Id == id);
            return entity == null ? null : MapToDetailDto(entity);
        }

        public DashboardStatsDto GetDashboardStats(DateTime? dateFrom, DateTime? dateTo, string? channel)
        {
            var query = _dbContext.Set<ApiCall>().AsNoTracking().AsQueryable();

            if (dateFrom.HasValue)
                query = query.Where(x => x.RequestDate >= dateFrom.Value);

            if (dateTo.HasValue)
                query = query.Where(x => x.RequestDate <= dateTo.Value);

            if (!string.IsNullOrWhiteSpace(channel))
            {
                var ch = channel;
                query = query.Where(x =>
                    x.Channel == ch ||
                    (x.Channel == null && x.RequestParam != null && (
                        x.RequestParam.Contains("\"ChannelId\":\"" + ch + "\"") ||
                        x.RequestParam.Contains("\"ChannelId\": \"" + ch + "\"") ||
                        x.RequestParam.Contains("\"channelId\":\"" + ch + "\"") ||
                        x.RequestParam.Contains("\"channelId\": \"" + ch + "\""))));
            }

            var total = query.Count();
            var successCount = query.Count(x => x.ResponseCode == "200");
            var totalAmount = query.Where(x => x.Amount.HasValue).Sum(x => x.Amount!.Value);

            // Pull only the two datetime columns needed for avg response time
            var responseTimes = query
                .Where(x => x.RequestDate.HasValue && x.ReponseTime.HasValue)
                .Select(x => new { x.RequestDate, x.ReponseTime })
                .ToList();

            double avgResponseTimeMs = responseTimes.Any()
                ? responseTimes.Average(x => (x.ReponseTime!.Value - x.RequestDate!.Value).TotalMilliseconds)
                : 0;

            // Materialize for in-memory channel resolution, then group
            var materialized = query
                .Select(x => new { x.Channel, x.RequestParam, x.ResponseCode, x.Amount })
                .ToList();

            var byChannel = materialized
                .GroupBy(x => !string.IsNullOrWhiteSpace(x.Channel)
                    ? x.Channel
                    : ExtractChannelIdFromJson(x.RequestParam) ?? "UNKNOWN")
                .Select(g => new ChannelBreakdown
                {
                    Channel = g.Key!,
                    Count = g.Count(),
                    SuccessCount = g.Count(x => x.ResponseCode == "200"),
                    FailCount = g.Count() - g.Count(x => x.ResponseCode == "200"),
                    TotalAmount = g.Where(x => x.Amount.HasValue).Sum(x => x.Amount!.Value)
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            var hourlyVolume = query
                .Where(x => x.RequestDate.HasValue)
                .GroupBy(x => x.RequestDate!.Value.Hour)
                .Select(g => new HourlyVolume { Hour = g.Key, Count = g.Count() })
                .OrderBy(x => x.Hour)
                .ToList();

            return new DashboardStatsDto
            {
                TotalTransactions = total,
                SuccessCount = successCount,
                FailureCount = total - successCount,
                SuccessRate = total > 0 ? Math.Round((double)successCount / total * 100, 2) : 0,
                TotalAmount = totalAmount,
                AvgResponseTimeMs = Math.Round(avgResponseTimeMs, 2),
                ByChannel = byChannel,
                HourlyVolume = hourlyVolume
            };
        }

        public List<string> GetDistinctChannels()
        {
            // Get channels from the DB column (non-null records)
            var dbChannels = _dbContext.Set<ApiCall>().AsNoTracking()
                .Where(x => x.Channel != null)
                .Select(x => x.Channel!)
                .Distinct().ToList();

            // Get ChannelId from RequestParam JSON for NULL channel records
            var nullChannelRecords = _dbContext.Set<ApiCall>().AsNoTracking()
                .Where(x => x.Channel == null && x.RequestParam != null)
                .Select(x => x.RequestParam!)
                .ToList();

            var jsonChannels = nullChannelRecords
                .Select(json => ExtractChannelIdFromJson(json))
                .Where(c => c != null)
                .Select(c => c!)
                .Distinct();

            return dbChannels.Union(jsonChannels)
                .Distinct()
                .OrderBy(x => x)
                .ToList();
        }

        public List<string> GetDistinctEndpoints() =>
            _dbContext.Set<ApiCall>().AsNoTracking()
                .Where(x => x.EndPoint != null)
                .Select(x => x.EndPoint!)
                .Distinct().OrderBy(x => x).ToList();

        public List<string> GetDistinctAPIServices() =>
            _dbContext.Set<ApiCall>().AsNoTracking()
                .Where(x => x.APIService != null)
                .Select(x => x.APIService!)
                .Distinct().OrderBy(x => x).ToList();

        private static TransactionDto MapToDto(ApiCall e)
        {
            var dto = new TransactionDto
            {
                Id = e.Id,
                Channel = ResolveChannel(e),
                EndPoint = e.EndPoint,
                RequestDate = e.RequestDate,
                ResponseCode = e.ResponseCode,
                Amount = e.Amount,
                APIService = e.APIService,
                Userid = e.Userid,
                RequestID = e.RequestID,
                TraceId = e.TraceId,
                ResponseTimeMs = e.RequestDate.HasValue && e.ReponseTime.HasValue
                    ? (e.ReponseTime.Value - e.RequestDate.Value).TotalMilliseconds
                    : null,
                IsSuccess = e.ResponseCode == "200"
            };
            ParseRequestParam(e.RequestParam, dto);
            return dto;
        }

        private static TransactionDetailDto MapToDetailDto(ApiCall e)
        {
            var dto = new TransactionDetailDto
            {
                Id = e.Id,
                Channel = ResolveChannel(e),
                EndPoint = e.EndPoint,
                RequestDate = e.RequestDate,
                ResponseCode = e.ResponseCode,
                Amount = e.Amount,
                APIService = e.APIService,
                Userid = e.Userid,
                RequestID = e.RequestID,
                TraceId = e.TraceId,
                ResponseTimeMs = e.RequestDate.HasValue && e.ReponseTime.HasValue
                    ? (e.ReponseTime.Value - e.RequestDate.Value).TotalMilliseconds
                    : null,
                IsSuccess = e.ResponseCode == "200",
                RequestParam = e.RequestParam,
                ResponseParam = e.ResponseParam,
                IpAddress = e.IpAddress,
                Controller = e.Controller,
                ReponseTime = e.ReponseTime,
                UserAgent = e.UserAgent
            };
            ParseRequestParam(e.RequestParam, dto);
            return dto;
        }

        private static void ParseRequestParam(string? json, TransactionDto dto)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                dto.SourceAccountId = GetJsonString(root, "sourceAccountId", "SourceAccountId", "sourceAccount");
                dto.DestinationAccountId = GetJsonString(root, "destinationAccountId", "DestinationAccountId", "destinationAccount");
                dto.Currency = GetJsonString(root, "currency", "Currency");
                dto.Remarks = GetJsonString(root, "remarks", "Remarks", "narration", "Narration");
                dto.ChannelReference = GetJsonString(root, "channelReference", "ChannelReference");
                dto.ChannelId = GetJsonString(root, "channelId", "ChannelId");
            }
            catch
            {
                // Malformed JSON — skip silently
            }
        }

        private static string? GetJsonString(JsonElement root, params string[] keys)
        {
            foreach (var key in keys)
                if (root.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String)
                    return prop.GetString();
            return null;
        }

        /// <summary>
        /// Resolves the actual channel by checking the DB column first,
        /// then falling back to ChannelId inside the RequestParam JSON.
        /// </summary>
        public static string ResolveChannel(ApiCall e)
        {
            if (!string.IsNullOrWhiteSpace(e.Channel))
                return e.Channel;

            var fromJson = ExtractChannelIdFromJson(e.RequestParam);
            return fromJson ?? "UNKNOWN";
        }

        /// <summary>
        /// Extracts ChannelId from the RequestParam JSON string.
        /// </summary>
        private static string? ExtractChannelIdFromJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                return GetJsonString(root, "channelId", "ChannelId");
            }
            catch
            {
                return null;
            }
        }
    }
}