namespace GameRecord;
using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;
using go.Components.Pages;

class GameRecord
{
    
    public int[] PlayerIdOrder { get; set; }= [0,1];// 棋手先後
    public bool IsPlayer1Turn { get; set; }= true;// 現在是換第一位下嗎?
    public List<int[]> StonesCoords { get; set; }= new List<int[]>(45);// 棋子座標紀錄
    public bool IsAnyoneResign { get; set; }= false;// 有人投子了嗎?

    int xAsc(int[] coord1, int[] coord2) => coord1.First().CompareTo(coord2.First());
    int yAsc(int[] coord1, int[] coord2) => coord1.Last().CompareTo(coord2.Last());
    
    public List<int[]> getSortedWhiteStones() => getSortedStones(true);
    public List<int[]> getSortedBlackStones() => getSortedStones(false);
    public List<int[]> getSortedStones(bool isOdd)
    {
      List<int[]> stonesInOrder = StonesCoords; 
      List<int[]> stonesToSort = new List<int[]>(stonesInOrder.Count);
      for(int i = 0; i < stonesInOrder.Count; i++)
        {
            if(isOdd && Int32.IsOddInteger(i) || !isOdd && !Int32.IsOddInteger(i))
            {
                stonesToSort.Add(stonesInOrder[i]);
            } 
            
        }
      stonesToSort.Sort(xAsc);
      stonesToSort.Sort(yAsc);
      return stonesToSort;     
    }

    public bool isNowMyTurn(bool isBlackStonePlayer)
    {
        return isBlackStonePlayer == IsPlayer1Turn;// 我持黑子而且現在輪到黑子下棋
    }

    public void switchTurn()
    {
        IsPlayer1Turn = !IsPlayer1Turn;
    }



}
class GameRecordHttpService{
    
    private readonly HttpClient _httpClient;// http用戶端物件生產工廠
    public GameRecord record = new GameRecord();
    public GameRecordHttpService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<GameRecord?> OnPutOrder(int wantedOrder, int grabNum)
    {
        
        Dictionary<String, int> data = new Dictionary<String, int>{
            ["playerID"] = record.PlayerIdOrder.First(),
            ["wantedOrder"] = wantedOrder,
            ["grabNum"] = grabNum
        };
        HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Put, "/gameRecord/order");
        httpRequestMessage.Content = JsonContent.Create(data, data.GetType());
        HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);
        if (httpResponseMessage.IsSuccessStatusCode)
        {
            bool isGameReady = await httpResponseMessage.Content.ReadFromJsonAsync<bool>();
            if (isGameReady)
            {
                try{
                    return await OnGet();
                } catch
                {
                    throw;
                }
                
            }
        } else {
            throw new Exception("決定先後未完成，請稍後再試");
        }
        return null;
    }

    

    public async Task OnPutStone(StoneButton.StoneButtonStatus stoneButtonStatus)
    {
        
        // 檢查規則
        bool isGoingToPick = stoneButtonStatus.isGoingToPick();
        if (isGoingToPick)
        {
            throw new Exception("目前未有手動提子功能");
        } else
        {

            // 回傳紀錄
            HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Put, "/gameRecord/stone");
            Dictionary<String, int> mapName_int = stoneButtonStatus.toMapName_int();
            httpRequestMessage.Content = JsonContent.Create(mapName_int, mapName_int.GetType());
            Exception e1 = new Exception("此下棋步驟未完成，請稍後再試");    
            try
            {
                HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);    
                if (!httpResponseMessage.IsSuccessStatusCode)
                {
                    throw e1;
                } else
                {
                    String msg = await httpResponseMessage.Content.ReadAsStringAsync();
                    if (!String.IsNullOrEmpty(msg))
                    {
                        throw new Exception(msg);    
                    }
                }
            }
            catch
            {
                throw;
            }
        }
        
    }
    public async Task<GameRecord?> OnGet()
    {

        
        HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/gameRecord");
        bool isPlayer1 = record.IsPlayer1Turn;
        httpRequestMessage.Content = JsonContent.Create(isPlayer1, isPlayer1.GetType());
        HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);

        if (httpResponseMessage.IsSuccessStatusCode)
        {
            Stream contentStream = await httpResponseMessage.Content.ReadAsStreamAsync();
            try
            {
                
                GameRecord? gameRecordNew = await JsonSerializer.DeserializeAsync<GameRecord>(contentStream);
                if(gameRecordNew is GameRecord){ 
                    record = gameRecordNew;
                    return gameRecordNew;
                }
                else
                {
                    string responseBody = await httpResponseMessage.Content.ReadAsStringAsync();
                    throw new Exception(responseBody);  
                } 
            } catch (Exception e)
            {
                string responseBody = await httpResponseMessage.Content.ReadAsStringAsync();
                throw new Exception(responseBody);
            }
            
        }
        return null;
    }

    public async Task OnPostResign()
    {
        
        HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, "/gameRecord/resign");
        bool isPlayer1 = record.IsPlayer1Turn;
        httpRequestMessage.Content = JsonContent.Create(isPlayer1, isPlayer1.GetType());
        Exception e1 = new Exception("此下棋步驟未完成，請稍後再試");  
        try
        {
            HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);    
            if (!httpResponseMessage.IsSuccessStatusCode)
            {
                throw e1;
            } else
            {
                String msg = await httpResponseMessage.Content.ReadAsStringAsync();
                if (!String.IsNullOrEmpty(msg))
                {
                    throw new Exception(msg);    
                }
            }
        }
        catch 
        {
            throw e1;
        }
    }
}