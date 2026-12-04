namespace GameRecord;
using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net;
using go.Components.Pages;
using Player;

enum CanIUpdateTheStage {
    Player1Turn,
    Player2Turn,
    RefreshPage
}
class GameRecord
{
    
    public int[] PlayerIdOrder { get; set; }= [0,1];// 棋手先後
    public bool IsPlayer1Turn { get; set; }= true;// 現在是換第一位下嗎?
    public List<int[]> StonesCoords { get; set; }= new List<int[]>(45);// 棋子座標紀錄
    public List<int> removedStoneIndexes { get; set; }= new List<int>(45);//對應座標紀錄index的提子
    public bool IsAnyoneResign { get; set; }= false;// 有人投子了嗎?

    int xAsc(int[] coord1, int[] coord2) => coord1.First().CompareTo(coord2.First());
    int yAsc(int[] coord1, int[] coord2) => coord1.Last().CompareTo(coord2.Last());

    int xAscThenYAsc(int[] coord1, int[] coord2)
    {
        int xCompare = xAsc(coord1, coord2);
        if(xCompare != 0) return xCompare;
        else
        {
            return yAsc(coord1, coord2);
        }
    }
    
    public List<int[]> getSortedWhiteStones() => getSortedStones(true);
    public List<int[]> getSortedBlackStones() => getSortedStones(false);
    public List<int[]> getSortedStones(bool isOdd)
    {
      List<int[]> stonesInOrder = StonesCoords; 
      List<int[]> stonesToSort = new List<int[]>(stonesInOrder.Count);
      for(int i = 0; i < stonesInOrder.Count; i++)
        {
            if(removedStoneIndexes.Contains(i)) continue;// 提過子的紀錄跳過
            if(isOdd && Int32.IsOddInteger(i) || !isOdd && !Int32.IsOddInteger(i))
            {
                stonesToSort.Add(stonesInOrder[i]);
            } 
            
        }
      stonesToSort.Sort(xAscThenYAsc);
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

    public override String ToString()
    {
        String PlayerIdOrderString = "";
        for (int i = 0; i<PlayerIdOrder.Count(); i++){
            PlayerIdOrderString += $"{PlayerIdOrder[i]},";
        }
        String StonesCoordsString = "";
        for (int i = 0; i<StonesCoords.Count(); i++)
        {
            StonesCoordsString += $"({StonesCoords[i][0]}, {StonesCoords[i][1]}),";
        }
        
        return base.ToString() +
        $"PlayerIdOrder = {PlayerIdOrderString}\n" +
        $"IsPlayer1Turn = {IsPlayer1Turn}\n" +
        $"StonesCoords = {StonesCoordsString}\n" +
        $"IsAnyoneResign = {IsAnyoneResign}";
    }



}
class GameRecordHttpService{
    
    private readonly HttpClient _httpClient;// http用戶端物件生產工廠
    public GameRecord record = new GameRecord();
    public GameRecordHttpService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<GameRecord?> OnPutOrder(int wantedOrder, int grabNum, int boardOrdinal, CanIUpdateTheStage myStage)
    {
        int playerId = record.PlayerIdOrder.First();
        int? playerIdFromBoard = getPlayerIdFromHomes(boardOrdinal);
        if(playerIdFromBoard is int) playerId = (int) playerIdFromBoard;
        Dictionary<String, int> data = new Dictionary<String, int>{
            // ["playerID"] = record.PlayerIdOrder.First(),
            ["playerID"] = playerId,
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
                    return await OnGet(boardOrdinal, myStage);
                } catch
                {
                    throw;
                }
                
            } else
            {
                return await WaitUntilMyTurn(boardOrdinal, myStage);
            }
        } else {
            throw new Exception("決定先後未完成，請稍後再試");
        }
    }

    public async Task<GameRecord?> WaitUntilMyTurn(int boardOrdinal, CanIUpdateTheStage myStage, int maxTimes = 20, int delayMilliSecond = 500)
    {
        GameRecord? recordNew = null;
        int timesForTrying = 0;
        try
        {
            recordNew = await OnGet(boardOrdinal, myStage);
            if(recordNew is GameRecord)
            {
                return recordNew;
            } else
            {
                // 無資料再等
                timesForTrying = maxTimes-1;
            }
        }
        catch
        {
            // 有問題再等
            timesForTrying = maxTimes-1;
        }   

        if(timesForTrying > 0)
        {
            await Task.Delay(delayMilliSecond);
            return await WaitUntilMyTurn(boardOrdinal, myStage);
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
                    } else
                    {
                        // do nothing
                    }
                }
            }
            catch
            {
                throw;
            }
        }
        
    }

    public int? getPlayerIdFromHomes(int? boardOrdinal)
    {
        if(Homes.playerList.Count > boardOrdinal && boardOrdinal is not null)
        {
          int i = (int) boardOrdinal;
          return Homes.playerList[i].id;
        }
        return null;
    }
    
    public async Task<GameRecord?> OnGet(int boardOrdinal, CanIUpdateTheStage myStage)
    {
        int? playerId = getPlayerIdFromHomes(boardOrdinal);
        if(playerId is null) throw new Exception("No player id");  
        HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/gameRecord");
        int myStageNum = (int) myStage;
        httpRequestMessage.Content = JsonContent.Create(myStageNum, myStageNum.GetType());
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

    public async Task<Dictionary<String, String>> OnPostResign()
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
                try
                {
                    Dictionary<String, String>? mapString = await httpResponseMessage.Content.ReadFromJsonAsync<Dictionary<String, String>>();
                    if(mapString is Dictionary<String, String>) return mapString;
                    
                }
                catch
                {
                    throw e1;
                }
                String msg = await httpResponseMessage.Content.ReadAsStringAsync();
                if (!String.IsNullOrEmpty(msg))
                {
                    throw new Exception(msg);    
                }else
                {
                    throw e1;
                }
            }
        }
        catch 
        {
            throw e1;
        }
    }

    public async Task<Dictionary<String, String>> OnGetResult()
    {
        HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/gameRecord/result");
        Exception e1 = new Exception("此步驟未完成，請稍後再試");  
        try
        {
            HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);    
            if (httpResponseMessage.IsSuccessStatusCode)
            {
                try
                {
                    Dictionary<String, String>? mapString = await httpResponseMessage.Content.ReadFromJsonAsync<Dictionary<String, String>>();
                    if(mapString is Dictionary<String, String>) return mapString;
                }
                catch
                {
                    throw;
                }
            }
        }
        catch
        {
            throw e1;
        }
        return null;
    }
    public async Task<bool> OnPostPlayer(int id, String name)
    {
        Dictionary<int, String> mapName_id = new()
        {
            [id] = name
        };
        HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, "/player");
        httpRequestMessage.Content = JsonContent.Create(mapName_id, mapName_id.GetType());
        HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);
        if (httpResponseMessage.IsSuccessStatusCode)
        {
            try
            {
                
                return await httpResponseMessage.Content.ReadFromJsonAsync<bool>();
            }
            catch
            {
                return false;
            }

        }
        return false;
    }

}