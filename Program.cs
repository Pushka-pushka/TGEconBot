using System.Text;
using System.Text.Json;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace EconomicAnalysisBot
{
    class Program
    {
        private static ITelegramBotClient _botClient;
        private static readonly HttpClient _httpClient = new HttpClient();
        private static string _deepSeekApiKey;

        static async Task Main(string[] args)
        {
            Console.WriteLine("Запуск бота экономического анализа...");

            // Загрузка конфигурации
            var config = LoadConfiguration();
            _deepSeekApiKey = config.DeepSeekApiKey;

            // Инициализация клиента Telegram
            _botClient = new TelegramBotClient(config.TelegramBotToken);

            // Проверка подключения
            try
            {
                var me = await _botClient.GetMeAsync();
                Console.WriteLine($"Бот {me.FirstName} успешно запущен!");
                Console.WriteLine($"Username: @{me.Username}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка подключения к Telegram: {ex.Message}");
                return;
            }

            // Настройка обработки сообщений
            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>(),
                ThrowPendingUpdates = true,
            };

            using var cts = new CancellationTokenSource();

            // Запуск обработки сообщений
            _botClient.StartReceiving(
                updateHandler: HandleUpdateAsync,
                pollingErrorHandler: HandlePollingErrorAsync,
                receiverOptions: receiverOptions,
                cancellationToken: cts.Token
            );

            Console.WriteLine("Бот запущен и ожидает сообщений...");
            Console.WriteLine("Нажмите Enter для остановки бота...");
            Console.ReadLine();
            
            cts.Cancel();
            Console.WriteLine("Бот остановлен.");
        }

        private static async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            // Обрабатываем только текстовые сообщения
            if (update.Message is not { } message || message.Text is not { } messageText)
                return;

            var chatId = message.Chat.Id;
            var userName = message.From?.FirstName ?? "Пользователь";

            Console.WriteLine($"Получено сообщение от {userName}: {messageText}");

            // Обработка команды /start
            if (messageText.StartsWith("/start"))
            {
                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: @"🤖 <b>Добро пожаловать в бот экономического анализа!</b>

Я помогу вам с анализом экономических вопросов, расчетами и консультациями.

<b>Доступные команды:</b>
/analyze [вопрос] - Анализ экономического вопроса
/help - Помощь и инструкции

Просто напишите ваш вопрос или используйте команду /analyze",
                    parseMode: ParseMode.Html,
                    cancellationToken: cancellationToken);
                return;
            }

            // Обработка команды /help
            if (messageText.StartsWith("/help"))
            {
                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: @"📊 <b>Помощь по боту экономического анализа</b>

<b>Как использовать:</b>
1. Напишите любой экономический вопрос
2. Используйте команду /analyze [ваш вопрос]
3. Бот предоставит детальный анализ

<b>Примеры вопросов:</b>
• Анализ инфляционных процессов
• Расчет экономических показателей
• Консультации по финансовым рынкам
• Макроэкономические тенденции",
                    parseMode: ParseMode.Html,
                    cancellationToken: cancellationToken);
                return;
            }

            // Обработка экономического анализа
            string userQuery;
            if (messageText.StartsWith("/analyze"))
            {
                userQuery = messageText["/analyze".Length..].Trim();
                if (string.IsNullOrEmpty(userQuery))
                {
                    await botClient.SendTextMessageAsync(
                        chatId: chatId,
                        text: "Пожалуйста, укажите вопрос для анализа. Пример: /analyze Каковы текущие тенденции инфляции?",
                        cancellationToken: cancellationToken);
                    return;
                }
            }
            else
            {
                userQuery = messageText.Trim();
            }

            await ProcessEconomicAnalysis(botClient, chatId, userQuery, cancellationToken);
        }

        // private static async Task ProcessEconomicAnalysis(ITelegramBotClient botClient, long chatId, string userQuery, CancellationToken cancellationToken)
        // {
        //     try
        //     {
        //         // Уведомляем пользователя о начале обработки
        //         await botClient.SendChatActionAsync(chatId, ChatAction.Typing, cancellationToken);
        //
        //         // Отправляем запрос к DeepSeek API
        //         var responseText = await CallDeepSeekApi(userQuery, cancellationToken);
        //
        //         if (string.IsNullOrEmpty(responseText))
        //         {
        //             await botClient.SendTextMessageAsync(
        //                 chatId: chatId,
        //                 text: "Не удалось получить ответ от сервиса анализа. Пожалуйста, попробуйте еще раз.",
        //                 cancellationToken: cancellationToken);
        //             return;
        //         }
        //
        //         Console.WriteLine($"Получен ответ от DeepSeek, длина: {responseText.Length} символов");
        //
        //         // Отправка ответа пользователю
        //         await SendLongMessage(botClient, chatId, responseText, cancellationToken);
        //     }
        //     catch (Exception ex)
        //     {
        //         Console.WriteLine($"Ошибка при обработке запроса: {ex.Message}");
        //         await botClient.SendTextMessageAsync(
        //             chatId: chatId,
        //             text: "❌ Произошла ошибка при обработке вашего запроса. Пожалуйста, попробуйте позже.",
        //             cancellationToken: cancellationToken);
        //     }
        // }
        
        private static async Task ProcessEconomicAnalysis(ITelegramBotClient botClient, long chatId, string userQuery, CancellationToken cancellationToken)
        {
            try
            {
                // Уведомляем пользователя о начале обработки - ПРАВИЛЬНЫЙ СИНТАКСИС
                await botClient.SendChatActionAsync(
                    chatId: chatId,
                    chatAction: ChatAction.Typing,
                    cancellationToken: cancellationToken
                );

                // Отправляем запрос к DeepSeek API
                var responseText = await CallDeepSeekApi(userQuery, cancellationToken);

                if (string.IsNullOrEmpty(responseText))
                {
                    await botClient.SendTextMessageAsync(
                        chatId: chatId,
                        text: "Не удалось получить ответ от сервиса анализа. Пожалуйста, попробуйте еще раз.",
                        cancellationToken: cancellationToken);
                    return;
                }

                Console.WriteLine($"Получен ответ от DeepSeek, длина: {responseText.Length} символов");

                // Отправка ответа пользователю
                await SendLongMessage(botClient, chatId, responseText, cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обработке запроса: {ex.Message}");
                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "❌ Произошла ошибка при обработке вашего запроса. Пожалуйста, попробуйте позже.",
                    cancellationToken: cancellationToken);
            }
        }

        private static async Task<string> CallDeepSeekApi(string userQuery, CancellationToken cancellationToken)
        {
            try
            {
                // Подготовка системного промпта для экономического анализа
                var systemPrompt = @"Вы - опытный экономист-аналитик. Ваша задача - предоставлять четкие, структурированные и содержательные ответы на экономические вопросы.

Требования к ответам:
1. Используйте профессиональную экономическую терминологию
2. Предоставляйте структурированный анализ
3. Приводите примеры и расчеты, где это уместно
4. Указывайте источники данных и методологию
5. Будьте объективны и опирайтесь на факты

Области экспертизы: макроэкономика, микроэкономика, финансы, банковское дело, международная экономика, экономическая политика.";

                // Создание запроса согласно документации DeepSeek API
                var requestData = new
                {
                    model = "deepseek-chat",
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = userQuery }
                    },
                    stream = false
                };

                var json = JsonSerializer.Serialize(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Добавляем авторизацию
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_deepSeekApiKey}");

                var response = await _httpClient.PostAsync(
                    "https://api.deepseek.com/chat/completions",
                    content,
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Ошибка API: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}");
                    return null;
                }

                var responseContent = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<DeepSeekResponse>(responseContent);

                return apiResponse?.choices?[0]?.message?.content;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при вызове DeepSeek API: {ex.Message}");
                return null;
            }
        }

        private static async Task SendLongMessage(ITelegramBotClient botClient, long chatId, string text, CancellationToken cancellationToken)
        {
            const int maxMessageLength = 4096;

            if (text.Length <= maxMessageLength)
            {
                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: text,
                    cancellationToken: cancellationToken);
                return;
            }

            // Разбиваем длинное сообщение на части
            for (int i = 0; i < text.Length; i += maxMessageLength)
            {
                var part = text.Substring(i, Math.Min(maxMessageLength, text.Length - i));
                
                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: part,
                    cancellationToken: cancellationToken);

                // Небольшая пауза между сообщениями
                await Task.Delay(100, cancellationToken);
            }
        }

        private static Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            var errorMessage = exception switch
            {
                ApiRequestException apiRequestException 
                    => $"Ошибка Telegram API:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
                _ => exception.ToString()
            };

            Console.WriteLine($"Ошибка обработки обновления: {errorMessage}");
            return Task.CompletedTask;
        }

        private static BotConfig LoadConfiguration()
        {
            // Получаем настройки из переменных окружения
            var telegramToken = Environment.GetEnvironmentVariable("7378037687:AAFieOAd_dsV1IeewGL1AucOqau0pnBa8_s");
            var deepSeekKey = Environment.GetEnvironmentVariable("sk-913afb3bbc574f028e05011ef6d13f7e");

            // Если переменные окружения не установлены, запрашиваем у пользователя
            if (string.IsNullOrEmpty(telegramToken))
            {
                Console.Write("Введите токен Telegram бота: ");
                telegramToken = Console.ReadLine();
            }

            if (string.IsNullOrEmpty(deepSeekKey))
            {
                Console.Write("Введите API ключ DeepSeek: ");
                deepSeekKey = Console.ReadLine();
            }

            if (string.IsNullOrEmpty(telegramToken) || string.IsNullOrEmpty(deepSeekKey))
            {
                Console.WriteLine("Ошибка: Необходимо указать токен бота и API ключ");
                Environment.Exit(1);
            }

            return new BotConfig(telegramToken, deepSeekKey);
        }
    }

    // Классы для десериализации ответа от DeepSeek API
    public class DeepSeekResponse
    {
        public List<Choice> choices { get; set; }
    }

    public class Choice
    {
        public Message message { get; set; }
    }

    public class Message
    {
        public string content { get; set; }
    }

    // Класс для хранения конфигурации
    public record BotConfig(string TelegramBotToken, string DeepSeekApiKey);
}