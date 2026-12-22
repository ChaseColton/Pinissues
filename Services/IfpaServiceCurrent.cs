using Pinissues.Models;
using System.Text.Json;

namespace Pinissues.Services;
public class IfpaServiceCurrent
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public IfpaServiceCurrent(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
        _http.BaseAddress = new Uri("https://api.ifpapinball.com/");
    }

    public async Task<IfpaSeriesStandingsResponse> GetRegionRankings()
    {
        string state = "IA";        // Two-letter state/province code
        int year = 2026;
        string apiKey = _config["Ifpa:ApiKey"];

        var relativeUrl = $"series/NACS/standings?year={year}&region_code={state}&api_key={apiKey}";
        var response = await _http.GetAsync(relativeUrl);

        if (!response.IsSuccessStatusCode)
        {
            var actualUrl = response.RequestMessage?.RequestUri?.ToString();
            throw new Exception($"Request failed: {actualUrl}");
        }

        var standings = await response.Content.ReadFromJsonAsync<IfpaSeriesStandingsResponse>();
        return standings ?? throw new Exception("Failed to deserialize IFPA standings response.");
    }


}
