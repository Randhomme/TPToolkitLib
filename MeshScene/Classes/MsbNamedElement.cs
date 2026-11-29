using System.ComponentModel.DataAnnotations;

namespace TPToolkitLib.MeshScene.Classes
{
    public class MsbNamedElement
    {
        [Required(AllowEmptyStrings = false, ErrorMessage = "The Name is required, and cannot be an empty string.")]
        public string Name { get; set; }

        public MsbNamedElement(string name)
        {
            Name = name;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
