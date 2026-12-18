public class GetDrawingsResponse
{
    public DrawingItems[] items;
}

[System.Serializable]
public class DrawingItems
{
    public long id;
    public string crop;
}