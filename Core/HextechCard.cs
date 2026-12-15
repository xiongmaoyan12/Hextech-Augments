namespace DeepSpaceHextech
{
    public enum HextechQuality
    {
        Silver,
        Gold,
        Prismatic
    }

    public sealed class HextechCard
    {
        public readonly string Id;
        public readonly string Name;
        public readonly HextechQuality Quality;
        public readonly string Category;
        public readonly string Description;

        public HextechCard(string id, string name, HextechQuality quality, string category, string description)
        {
            Id = id;
            Name = name;
            Quality = quality;
            Category = category;
            Description = description;
        }
    }
}
