namespace Toastingway;

public class SimpleGameInventoryItemComparer : IEqualityComparer<GameInventoryItem>
{
    public bool Equals(GameInventoryItem i1, GameInventoryItem i2)
    {
        return i1.ItemId == i2.ItemId
               && i1.BaseItemId == i2.BaseItemId;
    }

    public int GetHashCode(GameInventoryItem obj)
    {
        return HashCode.Combine(obj.ItemId, obj.BaseItemId);
    }
}
