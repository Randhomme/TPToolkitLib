namespace TPToolkitLib.MeshScene.Classes
{
    public class MsbBone : MsbElement
    {
        public string InfluenceMapName { get; set; } = string.Empty;
        public float RestLength { get; set; }
        public MsbBone(string name) : base(name)
        {
        }
    }
}
