internal sealed class BoardGoals
{
    public int Stones { get; private set; }
    public int Vases { get; private set; }
    public int Chalices { get; private set; }
    private int boxes;
    public bool IsComplete => Stones == 0 && Vases == 0 && boxes == 0;

    public void RegisterItem(ItemType type)
    {
        if (type == ItemType.Stone) Stones++;
        else if (type == ItemType.Vase) Vases++;
    }

    public void RegisterBox(int chalices)
    {
        boxes++;
        Chalices += chalices;
    }

    public void RemoveItem(ItemType type)
    {
        if (type == ItemType.Stone) Stones--;
        else if (type == ItemType.Vase) Vases--;
    }

    public void CollectChalices(int amount) { Chalices -= amount; }
    public void CompleteBox() { boxes--; }
}
