using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TPToolkitLib.MeshScene.Classes
{
    public class MsbScene : IValidatableObject
    {
        public static MsbScene None = new() { Name = "NONE" };
        [Required(AllowEmptyStrings = false, ErrorMessage = "The Name is required, and cannot be an empty string.")]
        public string Name { get; set; } = string.Empty;
        public MsbElement? RootMsbElement { get; set; }
        public IList<MsbNode> MsbNodes { get; } = [];
        public IList<MsbMesh> MsbMeshes { get; } = [];
        public IList<MsbBone> MsbBones { get; } = [];
        public IList<MsbAnimation> MsbAnimations { get; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            int i = 0;
            try
            {
                for (i = 0; i < MsbNodes.Count; i++)
                {
                    var node = MsbNodes[i];
                    Validator.ValidateObject(node, new(node), true);
                }
            }
            catch (Exception ex)
            {
                return [new($"MsbNode {i + 1}: {ex.Message}")];
            }
            try
            {
                for (i = 0; i < MsbMeshes.Count; i++)
                {
                    var mesh = MsbMeshes[i];
                    Validator.ValidateObject(mesh, new(mesh), true);
                }
            }
            catch (Exception ex)
            {
                return [new($"MsbMesh {i + 1}: {ex.Message}")];
            }
            try
            {
                for (i = 0; i < MsbBones.Count; i++)
                {
                    var bone = MsbBones[i];
                    Validator.ValidateObject(bone, new(bone), true);
                }
            }
            catch (Exception ex)
            {
                return [new($"MsbBone {i + 1}: {ex.Message}")];
            }
            try
            {
                for (i = 0; i < MsbAnimations.Count; i++)
                {
                    var animation = MsbAnimations[i];
                    Validator.ValidateObject(animation, new(animation), true);
                }
            }
            catch (Exception ex)
            {
                return [new($"MsbAnimation {i + 1}: {ex.Message}")];
            }
            return [ValidationResult.Success];
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
