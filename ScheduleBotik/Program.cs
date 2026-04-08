using System.Text.RegularExpressions;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

internal class Program
{
    static string[] weekSchedule = new string[6];
    static string userGroup;
    static int kurs;
    //Всё, что делает клиент - асинхронное
    async static void GetHelpMessage(ITelegramBotClient client, Update update)
    {
        string info = "📌 *Список доступных команд:*\n\n" +
                  "📖 /start — Запустить бота\n" +
                  "❓ /help — Показать это сообщение\n" +
                  "⏰ *Ближайшая пара* — Узнать, что идет следующим\n" +
                  "📅 *Расписание на сегодня* — Список пар на текущий день\n" +
                  "📆 *Расписание на завтра* — План на следующий день\n" +
                  "🗓 *Расписание на неделю* — Полный график\n" +
                  "🔄 *Обновить расписание* — Загрузить свежие данные";
        await client.SendMessage(update.Message.Chat.Id, info, replyMarkup: ReplyMarkups);
    }

    async static void GetStartMessage(ITelegramBotClient client, Update update)
    {
        long chatId = update.Message.Chat.Id;
        string firstName = update.Message.From?.FirstName ?? "студент";

        string welcomeText = $"👋 Привет, {firstName}!\n\n" +
                             "Я помогу тебе следить за расписанием. Чтобы начать, мне нужно узнать номер твоей группы.\n\n" +
                             "⚠️ **ВАЖНО:** Пожалуйста, вводи номер группы именно в том формате, который использует твой **учебный офис** (например, *РИС-25-4* или *ИБ-23-3*).\n\n" +
                             "👉 Если не уверен в точном написании, обязательно уточни его в учебном офисе своей образовательной программы, иначе я не смогу найти данные.";
        
        await client.SendMessage(chatId,welcomeText, replyMarkup: ReplyMarkups);
    }
    async static void GetMessage(ITelegramBotClient client, Update update, string message)
    {
        await client.SendMessage(update.Message.Chat.Id, message);
    }
    static ReplyKeyboardMarkup ReplyMarkups = new ReplyKeyboardMarkup(new[]
    {

        new KeyboardButton[]
        {
            new KeyboardButton("Ближайшая пара")
        },
        new KeyboardButton[]
        {
            new KeyboardButton("Расписание на сегодня"),
            new KeyboardButton("Расписание на завтра")
        },
        new KeyboardButton[]
        {
            new KeyboardButton("Расписание на неделю")
        },
        new KeyboardButton[]
        {
            new KeyboardButton("Обновить расписание")
        }
    })
    {
        ResizeKeyboard = true //Чтобы кнопки не были большими
    };
    static ReplyKeyboardRemove RemoveKeyboard = new ReplyKeyboardRemove();
    private static void Main(string[] args)
    {
        Host ScheduleBot = new Host("8656287848:AAG_X9aRibkczuOqSS61C5x0YfzWxNJwg3w");
        ScheduleBot.Start();
        ScheduleBot.OnMessage += DelegateMessage;
        Console.ReadLine();
    }

    private static async void HandleGroup(ITelegramBotClient client, Update update)
    {
        
        string textMessage = update.Message?.Text;
        Regex reg = new Regex(@"\d{2}");
        if (Methods.CheckGroupName(textMessage))
        {
            kurs = 0;
            Match match = reg.Match(textMessage);

            if (match.Success)
            {
                int admissionYear = Convert.ToInt32(match.Groups[0].Value);
                int currentYear = DateTime.Now.Year % 100;
                int currentMonth = DateTime.Now.Month;

                if (currentMonth >= 7)
                {
                    kurs = currentYear - admissionYear + 1;
                }
                else
                {
                    kurs = currentYear - admissionYear;
                }
                if (kurs == 0)
                {
                    kurs = 1;
                }
                if (kurs >= 5)
                {
                    userGroup = "";
                    throw new Exception("⚠️ **ВАЖНО:** Пожалуйста, вводи номер группы именно в том формате, который использует твой **учебный офис** (например, *РИС-25-4* или *ИБ-23-3*)");
                }
            }
            else
            {
                throw new Exception("⚠️ **ВАЖНО:** Пожалуйста, вводи номер группы именно в том формате, который использует твой **учебный офис** (например, *РИС-25-4* или *ИБ-23-3*)");
            }
            userGroup = textMessage.ToUpper();
            Methods.GetSchedulePerDay(userGroup, kurs, DateTime.Today, true);
            GetMessage(client, update, $"Группа {textMessage} успешно присвоена");
        }
        else
        {
            return;
        }
    }

 
    private static async void DelegateMessage(ITelegramBotClient client, Update update)
    {
        try
        {

            HandleGroup(client, update);
            switch (update.Message?.Text)
            {
                case "/start":
                    GetStartMessage(client, update);
                    break;
                case "/group":

                    break;
                case "/help":
                    GetHelpMessage(client, update);
                    break;
                case "Расписание на неделю":
                    DateTime now = DateTime.Now;
                    // Вычисляем количество дней, прошедших с понедельника
                    int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
                    //Расписание на сайте выкладывается в двух экземплярах и если
                    //день недели воскресенье, то на сайте еще может остаться старое расписание,
                    //но также появится новое. Для этого мы и ищем разницу в днях.
                    //Для воскресенья
                    if (diff == 0)
                    {
                        await Methods.DownloadHtml();
                        now.AddDays(1);
                        for (int i = 0; i < 6; i++)
                        {
                            GetMessage(client, update, Methods.GetSchedulePerDay(userGroup, kurs, now.AddDays(i)));
                        }
                    }
                    //Для любого друго дня недели - показать расписание на текущую неделю
                    else
                    {
                        DateTime startOfWeek = now.AddDays(-1 * diff);
                        for (int i = 0; i < 6; i++)
                        {
                            GetMessage(client, update, Methods.GetSchedulePerDay(userGroup, kurs, startOfWeek.AddDays(i)));
                        }
                    }
                    break;

                case "Расписание на сегодня":
                    GetMessage(client, update, Methods.GetSchedulePerDay(userGroup, kurs, DateTime.Today));
                    break;
                case "Расписание на завтра":
                    diff = (7 + (DateTime.Today.DayOfWeek - DayOfWeek.Monday)) % 7;
                    if (diff == 1)
                    {
                        GetMessage(client, update, "Завтра пар нет. Завтра воскресенье, время отдыхать");
                        return;
                    }
                    else if (diff == 0)
                    {
                        await Methods.DownloadHtml();
                    }
                    GetMessage(client, update, Methods.GetSchedulePerDay(userGroup, kurs, DateTime.Today.AddDays(1)));
                    break;

                case "Ближайшая пара":
                    GetMessage(client, update, Methods.GetNearlyLesson());
                    break;
                case "Обновить расписание":
                    await Methods.DownloadHtml();
                    GetMessage(client, update, "Расписание успешно загружено");
                    break;
                default:
                    return;

            }
        }
        catch(Exception ex)
        {
            GetMessage(client, update, ex.Message);
        }

    }


    

}