namespace GameRecord;
using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;


class GameRecord
{
    
    public int[] PlayerIdOrder { get; set; }= [];// 棋手先後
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

}
class GameRecordHttpService{
    
    private readonly HttpClient _httpClient;// http用戶端物件生產工廠
    public GameRecord record = new GameRecord();
    public GameRecordHttpService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task OnGet()
    {

        HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/gameRecord");
        bool isPlayer1 = record.IsPlayer1Turn;
        httpRequestMessage.Content = JsonContent.Create(isPlayer1, isPlayer1.GetType());
        HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);

        if (httpResponseMessage.IsSuccessStatusCode)
        {
            Stream contentStream = await httpResponseMessage.Content.ReadAsStreamAsync();
            // var utf8Reader = new Utf8JsonReader(jsonUtf8Bytes);
            //     GameRecord gameRecordFromJSON = 
            //     JsonSerializer.Deserialize<GameRecord>(ref utf8Reader)!;
            GameRecord? gameRecordNew = await JsonSerializer.DeserializeAsync
            <GameRecord>(contentStream);
            if(gameRecordNew is GameRecord) record = gameRecordNew;
            else throw new Exception("No gameRecord");
        }
    }



}