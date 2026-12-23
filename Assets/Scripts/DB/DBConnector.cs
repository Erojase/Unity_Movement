
using Newtonsoft.Json;
using System.Net.Http;
using System.Threading.Tasks;
using System;
using UnityEngine;

public class DBConnector
{

    private readonly string apiUrl;

    public DBConnector(string apiUrl)
    {
        this.apiUrl = apiUrl;
    }

    public async Task<T> Get<T>(string endpoint)
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"{apiUrl}/{endpoint}");
            response.EnsureSuccessStatusCode();
            var responseJson = await response.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<T>(responseJson);
            return data;
        }
        catch (Exception ex)
        {
            // Type only: ex.Message can contain the database URL.
            Debug.LogError($"DB GET {endpoint} failed: {ex.GetType().Name}");
            return default(T);
        }
    }

    public async Task<bool> Post<T>(string endpoint, T data)
    {
        try
        {
            using var client = new HttpClient();
            var requestData = new StringContent(JsonConvert.SerializeObject(data));
            requestData.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            var response = await client.PostAsync($"{apiUrl}/{endpoint}", requestData);
            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"DB POST {endpoint} failed: {ex.GetType().Name}");
            return false;
        }
    }

}
