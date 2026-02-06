using Microsoft.AspNetCore.Mvc;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

public class SiteCheckerController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Index(string url)
    {
        // 1) Валидация на входа
        if (string.IsNullOrWhiteSpace(url))
        {
            ViewBag.ResultTitle = "Липсва адрес";
            ViewBag.Result = "Моля, въведи URL адрес.";
            ViewBag.ResultClass = "sc-bad";
            return View();
        }

        url = url.Trim();

        // 2) Добавяме https:// ако липсва
        if (!url.StartsWith("http://") && !url.StartsWith("https://"))
        {
            url = "https://" + url;
        }

        // 3) Проверка за валиден URL
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            ViewBag.ResultTitle = "Невалиден адрес";
            ViewBag.Result = "Моля, въведи валиден URL (пример: https://example.com).";
            ViewBag.ResultClass = "sc-bad";
            return View();
        }

        // 4) HttpClient настройки:
        // - AllowAutoRedirect = false -> за да виждаш 301/302 (не следва redirect автоматично)
        // - UseProxy = false -> често оправя “An error occurred while sending the request.”
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            UseProxy = false
        };

        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        try
        {
            // 5) Request
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("mpt_site_checker/1.0");

            // Форсираме HTTP/1.1 (по-стабилно при някои мрежи/проксита)
            request.Version = HttpVersion.Version11;
            request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;

            // 6) Send (само headers, не теглим цялото тяло)
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);

            int status = (int)response.StatusCode;

            ViewBag.Result = $"HTTP статус: <b>{status}</b><br>{GetExplanation(status)}";

            // 7) Ако е redirect, показваме и към къде
            if (status == 301 || status == 302)
            {
                string? location = response.Headers.Location?.ToString();
                if (!string.IsNullOrWhiteSpace(location))
                {
                    ViewBag.Result += $"<br><span class='text-muted small'>Redirect към: {location}</span>";
                }
            }

            // 8) Визуални класове за UI
            if (status >= 200 && status <= 299)
            {
                ViewBag.ResultTitle = "Сайтът отговаря";
                ViewBag.ResultClass = "sc-ok";
            }
            else if (status == 301 || status == 302)
            {
                ViewBag.ResultTitle = "Пренасочване";
                ViewBag.ResultClass = "sc-warn";
            }
            else
            {
                ViewBag.ResultTitle = "Сайтът отговаря, но има проблем";
                ViewBag.ResultClass = "sc-warn";
            }
        }
        catch (Exception ex)
        {
            ViewBag.ResultTitle = "Грешка при заявката";
            ViewBag.Result =
                "Сайтът не отговаря – грешка при заявката.<br>" +
                $"<span class='text-muted small'>Детайли: {ex.Message}</span>";
            ViewBag.ResultClass = "sc-bad";
        }

        return View();
    }

    private string GetExplanation(int status)
    {
        return status switch
        {
            200 => "OK – Всичко работи",
            301 or 302 => "Redirect – Пренасочване",
            403 => "Forbidden – Забранен достъп",
            404 => "Not Found – Страницата липсва",
            500 => "Server Error – Сървърна грешка",
            _ => "Друг статус код"
        };
    }
}
