using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using InstaParser.Data;
using InstaParser.Data.Entities;
using InstaParser.Models;
using Microsoft.EntityFrameworkCore;

namespace InstaParser.Services
{
    public interface IAccountIndexerService
    {
        Task<bool> ProcessBatchAsync();
        Task<bool> SendToIndexerAsync(List<AccountIndexPayload> payloads);
    }

    public class AccountIndexerService : IAccountIndexerService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly HttpClient _httpClient;
        private readonly ILogger<AccountIndexerService> _logger;
        private readonly string _indexerUrl = "https://cryptordy-vecdord-f3fa.twc1.net/add-items";

        public AccountIndexerService(
            ApplicationDbContext dbContext,
            HttpClient httpClient,
            ILogger<AccountIndexerService> logger)
        {
            _dbContext = dbContext;
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<bool> ProcessBatchAsync()
        {
            try
            {
                _logger.LogInformation("Начало процесса индексации аккаунтов");
                
                // Получаем 100 записей для индексации
                _logger.LogInformation("Выполняем запрос к базе данных для получения аккаунтов");
                var accountsToIndex = await _dbContext.AccountAnalyses
                    .Include(a => a.InstagramUser)
                    .Where(a => !a.Indexed && !a.IsDanger && !a.Description.Contains("Biography not in Russian."))
                    .Take(100)
                    .ToListAsync();

                _logger.LogInformation("Найдено {0} аккаунтов для индексации", accountsToIndex.Count);

                if (!accountsToIndex.Any())
                {
                    _logger.LogInformation("Нет аккаунтов для индексации");
                    return true;
                }

                // Формируем данные для отправки
                _logger.LogInformation("Формирование данных для отправки");
                var payloads = accountsToIndex
                    .Select(a => new AccountIndexPayload
                    {
                        Description = a.Description,
                        Category = a.Category,
                        Instagram = a.InstagramUser.Username,
                        IsExpert = a.IsExpert
                    })
                    .ToList();

                _logger.LogInformation("Сформировано {0} объектов для отправки", payloads.Count);

                // Отправляем данные на сервер
                bool success = await SendToIndexerAsync(payloads);

                if (success)
                {
                    // Помечаем записи как проиндексированные
                    foreach (var account in accountsToIndex)
                    {
                        account.Indexed = true;
                    }
                    
                    await _dbContext.SaveChangesAsync();
                    _logger.LogInformation($"Успешно проиндексировано {accountsToIndex.Count} аккаунтов");
                }

                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при индексации аккаунтов");
                return false;
            }
        }

        public async Task<bool> SendToIndexerAsync(List<AccountIndexPayload> payloads)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                
                var json = JsonSerializer.Serialize(payloads, options);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _logger.LogInformation($"Отправка на индексацию: {payloads.Count} аккаунтов");

                var response = await _httpClient.PostAsync(_indexerUrl, content);
                response.EnsureSuccessStatusCode();
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при отправке данных на сервер индексации");
                return false;
            }
        }
    }
} 