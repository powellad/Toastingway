namespace Toastingway.Models;

[Serializable]
public class CategoryRuleConfig
{
    public bool Enabled { get; set; } = true;

    public byte MinimumRarity { get; set; } = 0;

    public bool HqOnly { get; set; } = false;

    public uint MinimumQuantity { get; set; } = 1;
}
