using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Text;
using TPToolkitLib.Enums;
using TPToolkitLib.Exceptions;
using TPToolkitLib.Mesh.Classes;
using TPToolkitLib.MeshScene.Classes;
using TPToolkitLib.MeshScene.Enums;

namespace TPToolkitLib.Tools
{
    public static class MsbTool
    {
        #region Public methods

        public static MsbScene MeshSceneFromMsbs(string[] msbFilePaths)
        {
            var msbScene = new MsbScene();
            for (int i = 0; i < msbFilePaths.Length; i++)
            {
                var msbFilePath = msbFilePaths[i];
                var tempMsbScene = MeshSceneFromMsb(msbFilePath);
                MergeMeshScenes(msbScene, tempMsbScene);
            }
            return msbScene;
        }

        public static MsbScene MeshSceneFromMsb(string msbFilePath)
        {
            return ReadMsb(msbFilePath);
        }

        public static void ImportMsbSceneFromMsbs(MsbScene msbScene, string[] msbFilePaths)
        {
            for (int i = 0; i < msbFilePaths.Length; i++)
            {
                var msbFilePath = msbFilePaths[i];
                ImportMsbSceneFromMsb(msbScene, msbFilePath);
            }
        }

        public static void ImportMsbSceneFromMsb(MsbScene msbScene, string msbFilePath)
        {
            var tempMsbScene = MeshSceneFromMsb(msbFilePath);
            MergeMeshScenes(msbScene, tempMsbScene);
        }

        public static void MeshSceneToMsb(MsbScene msbScene, string msbFilePath)
        {
            WriteMsbSceneToMsb(msbScene, msbFilePath);
        }

        public static void MergeMeshScenes(MsbScene msbScene1, MsbScene msbScene2)
        {
            msbScene1.Name = msbScene2.Name;
            msbScene1.RootMsbElement = msbScene2.RootMsbElement;
            for (int i = 0; i < msbScene2.MsbNodes.Count; i++)
            {
                msbScene1.MsbNodes.Add(msbScene2.MsbNodes[i]);
            }
            for (int i = 0; i < msbScene2.MsbMeshes.Count; i++)
            {
                msbScene1.MsbMeshes.Add(msbScene2.MsbMeshes[i]);
            }
            for (int i = 0; i < msbScene2.MsbBones.Count; i++)
            {
                msbScene1.MsbBones.Add(msbScene2.MsbBones[i]);
            }
            for (int i = 0; i < msbScene2.MsbAnimations.Count; i++)
            {
                msbScene1.MsbAnimations.Add(msbScene2.MsbAnimations[i]);
            }
        }

        public static MdbMesh LoadMdbMeshFromMsbMesh(MsbMesh msbMesh)
        {
            return MdbTool.MeshFromMdb(Path.Combine(TPGameTool.TPAppSettings.MeshesDirectory, $"{msbMesh.Name}.mdb"), false);
        }

        #endregion

        #region Private methods

        private static MsbScene ReadMsb(string msbFilePath)
        {
            try
            {
                var msbScene = new MsbScene();
                int id = -1;
                IList<int> nodeIds = [];
                IList<int> nodeParentIds = [];
                IList<int> meshIds = [];
                IList<int> meshParentIds = [];
                IList<int> boneIds = [];
                IList<int> boneParentIds = [];
                IList<int> nodeMotionIds = [];
                using (var msbReader = new BinaryReader(File.OpenRead(msbFilePath)))
                {
                    int i = 0;

                    // Skip 16 bytes (mesh scene size)
                    msbReader.BaseStream.Seek(16, SeekOrigin.Current);

                    // Mesh scene name
                    int nameLength = msbReader.ReadInt32(); // 01 00 00 00
                    msbScene.Name = new string(msbReader.ReadChars(nameLength));

                    // Root element id
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 02 00 00 00
                    id = msbReader.ReadInt32();

                    // Nodes - Size
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 03 00 00 00
                    int nodesSize = msbReader.ReadInt32();

                    // Nodes - Element(s)
                    try
                    {
                        for (i = 0; i < nodesSize; i++)
                        {
                            msbScene.MsbNodes.Add(ReadNodeFromMsb(msbReader, nodeIds, nodeParentIds));
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new TPException($"Node {i + 1}: {ex.Message}", ex);
                    }

                    // Meshes - Size
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0D 00 00 00
                    int meshesSize = msbReader.ReadInt32();

                    // Meshes - Element(s)
                    try
                    {
                        for (i = 0; i < meshesSize; i++)
                        {
                            msbScene.MsbMeshes.Add(ReadMeshFromMsb(msbReader, meshIds, meshParentIds));
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new TPException($"Mesh {i + 1}: {ex.Message}", ex);
                    }

                    // Bones - Size
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0F 00 00 00
                    int bonesSize = msbReader.ReadInt32();

                    // Bones - Element(s)
                    try
                    {
                        for (i = 0; i < bonesSize; i++)
                        {
                            msbScene.MsbBones.Add(ReadBoneFromMsb(msbReader, boneIds, boneParentIds));
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new TPException($"Bone {i + 1}: {ex.Message}", ex);
                    }

                    // Animations - Size
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 13 00 00 00
                    int animationsSize = msbReader.ReadInt32();

                    // Animations - Element(s)
                    try
                    {
                        for (i = 0; i < animationsSize; i++)
                        {
                            msbScene.MsbAnimations.Add(ReadAnimationFromMsb(msbReader, nodeMotionIds));
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new TPException($"Animation {i + 1}: {ex.Message}", ex);
                    }
                }

                // Get root element
                msbScene.RootMsbElement = GetElementFromId(id, msbScene, nodeIds, meshIds, boneIds);

                // Set parent for every element and motion
                for (int i = 0; i < msbScene.MsbNodes.Count; i++)
                {
                    var msbNode = msbScene.MsbNodes[i];
                    msbNode.Parent = GetElementFromId(nodeParentIds[i], msbScene, nodeIds, meshIds, boneIds);
                }
                for (int i = 0; i < msbScene.MsbMeshes.Count; i++)
                {
                    var msbMesh = msbScene.MsbMeshes[i];
                    msbMesh.Parent = GetElementFromId(meshParentIds[i], msbScene, nodeIds, meshIds, boneIds);
                }
                for (int i = 0; i < msbScene.MsbBones.Count; i++)
                {
                    var msbBone = msbScene.MsbBones[i];
                    msbBone.Parent = GetElementFromId(boneParentIds[i], msbScene, nodeIds, meshIds, boneIds);
                }
                int nodeMotionCount = 0;
                for (int i = 0; i < msbScene.MsbAnimations.Count; i++)
                {
                    var msbAnimation = msbScene.MsbAnimations[i];
                    for (int j = 0; j < msbAnimation.MsbMotions.Count; j++)
                    {
                        var msbMotion = msbAnimation.MsbMotions[j];
                        msbMotion.MsbElement = GetElementFromId(nodeMotionIds[j + nodeMotionCount], msbScene, nodeIds, meshIds, boneIds);
                    }
                    nodeMotionCount += msbAnimation.MsbMotions.Count;
                }
                return msbScene;
            }
            catch (Exception ex)
            {
                throw new TPException($"{Path.GetFileName(msbFilePath)}: {ex.Message}", ex);
            }
        }

        private static void WriteMsbSceneToMsb(MsbScene msbScene, string msbFilePath)
        {
            try
            {
                Validator.ValidateObject(msbScene, new(msbScene), true);
                using (var msbWriter = new BinaryWriter(File.Open(msbFilePath, FileMode.Create)))
                {
                    msbWriter.Write(0);
                    msbWriter.Write(0);
                    msbWriter.Write(0);

                    // Mesh scene name
                    msbWriter.Write(1);
                    msbWriter.Write(msbScene.Name.Length);
                    msbWriter.Write(Encoding.Default.GetBytes(msbScene.Name));

                    // Root element id
                    msbWriter.Write(2);
                    msbWriter.Write(GetIdFromElement(msbScene.RootMsbElement, msbScene));

                    // Nodes - Size
                    msbWriter.Write(3);
                    msbWriter.Write(msbScene.MsbNodes.Count);

                    // Nodes - Element
                    for (int i = 0; i < msbScene.MsbNodes.Count; i++)
                    {
                        var msbNode = msbScene.MsbNodes[i];
                        WriteMsbNodeToMsb(msbNode, msbScene, i, msbWriter);
                    }

                    var elementId = msbScene.MsbNodes.Count;

                    // Meshes - Size
                    msbWriter.Write(13);
                    msbWriter.Write(msbScene.MsbMeshes.Count);

                    // Meshes - Element
                    for (int i = 0; i < msbScene.MsbMeshes.Count; i++)
                    {
                        var msbMesh = msbScene.MsbMeshes[i];
                        WriteMsbMeshToMsb(msbMesh, msbScene, i + elementId, msbWriter);
                    }

                    elementId += msbScene.MsbMeshes.Count;

                    // Bones - Size
                    msbWriter.Write(15);
                    msbWriter.Write(msbScene.MsbBones.Count);

                    // Bones - Element
                    for (int i = 0; i < msbScene.MsbBones.Count; i++)
                    {
                        var msbBone = msbScene.MsbBones[i];
                        WriteMsbBoneToMsb(msbBone, msbScene, i + elementId, msbWriter);
                    }

                    // Animations - Size
                    msbWriter.Write(19);
                    msbWriter.Write(msbScene.MsbAnimations.Count);

                    // Animations - Element
                    for (int i = 0; i < msbScene.MsbAnimations.Count; i++)
                    {
                        var msbAnimation = msbScene.MsbAnimations[i];
                        WriteMsbAnimationToMsb(msbAnimation, msbScene, msbWriter);
                    }

                    var pos = msbWriter.BaseStream.Position;
                    msbWriter.BaseStream.Seek(0, SeekOrigin.Begin);
                    msbWriter.Write(pos);
                    msbWriter.Write((int)pos - 12);
                    msbWriter.BaseStream.Seek(0, SeekOrigin.End);

                    // Ending strings
                    WriteEndingStringsToMsb(msbWriter);
                }
            }
            catch (Exception ex)
            {
                throw new TPException($"{Path.GetFileName(msbFilePath)}: {ex.Message}", ex);
            }
        }

        #endregion

        #region Read msb

        private static MsbNode ReadNodeFromMsb(BinaryReader msbReader, IList<int> ids, IList<int> parentIds)
        {
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 04 00 00 00 + node length

            // Id
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 02 00 00 00
            ids.Add(msbReader.ReadInt32());

            // Parent id
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 05 00 00 00
            parentIds.Add(msbReader.ReadInt32());

            // Type (can ignore)
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 06 00 00 00

            // Name
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 01 00 00 00
            int nodeNameLength = msbReader.ReadInt32();

            var msbNode = new MsbNode(new string(msbReader.ReadChars(nodeNameLength)));

            // Pivot position
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 07 00 00 00
            msbNode.Pivot = new(msbReader.ReadSingle(), msbReader.ReadSingle(), msbReader.ReadSingle());

            // Element (position)
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float x = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float y = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float z = msbReader.ReadSingle();
            msbNode.Position = new(x, y, z);

            // Element (rotation)
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float yaw = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float pitch = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float roll = msbReader.ReadSingle();
            msbNode.Rotation = new(yaw, pitch, roll);

            // Attributes - Size
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 09 00 00 00
            int attributesSize = msbReader.ReadInt32();

            // Attributes - Element
            int i = 0;
            try
            {
                for (i = 0; i < attributesSize; i++)
                {
                    var msbAttribute = new MsbAttribute();
                    msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 0A 00 00 00 + attribute length

                    // AttributeName
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0B 00 00 00
                    int attributeNameLength = msbReader.ReadInt32();
                    var attributeName = new string(msbReader.ReadChars(attributeNameLength));
                    msbAttribute.AttributeName = GetAttributeName(attributeName);

                    // DescriptorName
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0C 00 00 00
                    int descriptorNameLength = msbReader.ReadInt32();
                    msbAttribute.DescriptorName = new string(msbReader.ReadChars(descriptorNameLength));

                    msbNode.MsbAttributes.Add(msbAttribute);
                }
            }
            catch (Exception ex)
            {
                throw new TPException($"Attribute {i + 1}: {ex.Message}", ex);
            }

            return msbNode;
        }

        private static MsbMesh ReadMeshFromMsb(BinaryReader msbReader, IList<int> ids, IList<int> parentIds)
        {
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 0E 00 00 00 + mesh length

            // Id
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 02 00 00 00
            ids.Add(msbReader.ReadInt32());

            // Parent id
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 05 00 00 00
            parentIds.Add(msbReader.ReadInt32());

            // Type (can ignore)
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 06 00 00 00

            // Name
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 01 00 00 00
            int meshNameLength = msbReader.ReadInt32();

            var msbMesh = new MsbMesh(new string(msbReader.ReadChars(meshNameLength)));

            // Pivot position
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 07 00 00 00
            msbMesh.Pivot = new(msbReader.ReadSingle(), msbReader.ReadSingle(), msbReader.ReadSingle());

            // Element (position)
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float x = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float y = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float z = msbReader.ReadSingle();
            msbMesh.Position = new(x, y, z);

            // Element (rotation)
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float yaw = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float pitch = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float roll = msbReader.ReadSingle();
            msbMesh.Rotation = new(yaw, pitch, roll);

            // Attributes - Size
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 09 00 00 00
            int attributesSize = msbReader.ReadInt32();

            // Attributes - Element
            int i = 0;
            try
            {
                for (i = 0; i < attributesSize; i++)
                {
                    var msbAttribute = new MsbAttribute();
                    msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 0A 00 00 00 + attribute length

                    // AttributeName
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0B 00 00 00
                    int attributeNameLength = msbReader.ReadInt32();
                    var attributeName = new string(msbReader.ReadChars(attributeNameLength));
                    msbAttribute.AttributeName = GetAttributeName(attributeName);

                    // DescriptorName
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0C 00 00 00
                    int descriptorNameLength = msbReader.ReadInt32();
                    msbAttribute.DescriptorName = new string(msbReader.ReadChars(descriptorNameLength));

                    msbMesh.MsbAttributes.Add(msbAttribute);
                }
            }
            catch (Exception ex)
            {
                throw new TPException($"Attribute {i + 1}: {ex.Message}", ex);
            }
            
            return msbMesh;
        }

        private static MsbBone ReadBoneFromMsb(BinaryReader msbReader, IList<int> ids, IList<int> parentIds)
        {
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 10 00 00 00 + bone length

            // Id
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 02 00 00 00
            ids.Add(msbReader.ReadInt32());

            // Parent id
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 05 00 00 00
            parentIds.Add(msbReader.ReadInt32());

            // Type (can ignore)
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 06 00 00 00

            // Name
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 01 00 00 00
            int boneNameLength = msbReader.ReadInt32();

            var msbBone = new MsbBone(new string(msbReader.ReadChars(boneNameLength)));

            // Pivot position
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 07 00 00 00
            msbBone.Pivot = new(msbReader.ReadSingle(), msbReader.ReadSingle(), msbReader.ReadSingle());

            // Element (position)
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float x = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float y = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float z = msbReader.ReadSingle();
            msbBone.Position = new(x, y, z);

            // Element (rotation)
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float yaw = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float pitch = msbReader.ReadSingle();
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 08 00 00 00
            float roll = msbReader.ReadSingle();
            msbBone.Rotation = new(yaw, pitch, roll);

            // Attributes - Size
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 09 00 00 00
            int attributesSize = msbReader.ReadInt32();

            // Attributes - Element
            int i = 0;
            try
            {
                for (i = 0; i < attributesSize; i++)
                {
                    var msbAttribute = new MsbAttribute();
                    msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 0A 00 00 00 + attribute length

                    // AttributeName
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0B 00 00 00
                    int attributeNameLength = msbReader.ReadInt32();
                    var attributeName = new string(msbReader.ReadChars(attributeNameLength));
                    msbAttribute.AttributeName = GetAttributeName(attributeName);

                    // DescriptorName
                    msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 0C 00 00 00
                    int descriptorNameLength = msbReader.ReadInt32();
                    msbAttribute.DescriptorName = new string(msbReader.ReadChars(descriptorNameLength));

                    msbBone.MsbAttributes.Add(msbAttribute);
                }
            }
            catch (Exception ex)
            {
                throw new TPException($"Attribute {i + 1}: {ex.Message}", ex);
            }

            // Influence Map Name
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 11 00 00 00
            int influenceMapNameLength = msbReader.ReadInt32();
            msbBone.InfluenceMapName = new string(msbReader.ReadChars(influenceMapNameLength));

            // Rest Length
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 12 00 00 00
            msbBone.RestLength = msbReader.ReadSingle();

            return msbBone;
        }

        private static MsbAnimation ReadAnimationFromMsb(BinaryReader msbReader, IList<int> nodeMotionIds)
        {
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 14 00 00 00 + animation length

            // Name
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 01 00 00 00
            int animationNameLength = msbReader.ReadInt32();

            var msbAnimation = new MsbAnimation(new string(msbReader.ReadChars(animationNameLength)));

            // Duration
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 15 00 00 00
            msbAnimation.Duration = msbReader.ReadSingle();

            // Node Motion Count
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 16 00 00 00
            int nodeMotionCount = msbReader.ReadInt32();

            for (int i = 0; i < nodeMotionCount; i++)
            {
                msbAnimation.MsbMotions.Add(ReadMotionFromMsb(msbReader, nodeMotionIds));
            }

            return msbAnimation;
        }

        private static MsbMotion ReadMotionFromMsb(BinaryReader msbReader, IList<int> nodeMotionIds)
        {
            var msbMotion = new MsbMotion();

            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 17 00 00 00
            nodeMotionIds.Add(msbReader.ReadInt32());

            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 18 00 00 00 + motion length

            ReadChannelFromMsb(msbReader, msbMotion.MsbChannel1);
            ReadChannelFromMsb(msbReader, msbMotion.MsbChannel2);
            ReadChannelFromMsb(msbReader, msbMotion.MsbChannel3);
            ReadChannelFromMsb(msbReader, msbMotion.MsbChannel4);
            ReadChannelFromMsb(msbReader, msbMotion.MsbChannel5);
            ReadChannelFromMsb(msbReader, msbMotion.MsbChannel6);

            return msbMotion;
        }

        private static void ReadChannelFromMsb(BinaryReader msbReader, IList<MsbKeyframe> channel)
        {
            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 19 00 00 00 + channel length

            // Keyframes - Size
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 1A 00 00 00
            int keyframesSize = msbReader.ReadInt32();

            for (int i = 0; i < keyframesSize; i++)
            {
                channel.Add(ReadKeyframeFromMsb(msbReader));
            }
        }

        private static MsbKeyframe ReadKeyframeFromMsb(BinaryReader msbReader)
        {
            var msbKeyframe = new MsbKeyframe();

            msbReader.BaseStream.Seek(8, SeekOrigin.Current); // 1B 00 00 00 + keyframe length

            // Time
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 1C 00 00 00
            msbKeyframe.Time = msbReader.ReadSingle();

            // Value
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 1D 00 00 00
            msbKeyframe.Value = msbReader.ReadSingle();

            // Value
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 1E 00 00 00
            msbKeyframe.Smoothing = msbReader.ReadInt32();

            // Tension
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 1F 00 00 00
            msbKeyframe.Tension = msbReader.ReadSingle();

            // Continuity
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 20 00 00 00
            msbKeyframe.Continuity = msbReader.ReadSingle();

            // Bias
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 21 00 00 00
            msbKeyframe.Bias = msbReader.ReadSingle();

            // Incoming Tangent
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 22 00 00 00
            msbKeyframe.IncomingTangent = msbReader.ReadSingle();

            // Outgoing Tangent
            msbReader.BaseStream.Seek(4, SeekOrigin.Current); // 23 00 00 00
            msbKeyframe.OutgoingTangent = msbReader.ReadSingle();

            return msbKeyframe;
        }

        #endregion

        #region Write msb

        private static void WriteMsbNodeToMsb(MsbNode msbNode, MsbScene msbScene, int id, BinaryWriter msbWriter)
        {
            msbWriter.Write(4);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            // ID
            msbWriter.Write(2);
            msbWriter.Write(id);

            // Parent ID
            msbWriter.Write(5);
            msbWriter.Write(GetIdFromElement(msbNode.Parent, msbScene));

            // Type
            msbWriter.Write(6);
            msbWriter.Write(0);

            // Name
            msbWriter.Write(1);
            msbWriter.Write(msbNode.Name.Length);
            msbWriter.Write(Encoding.Default.GetBytes(msbNode.Name));

            // Pivot Position
            msbWriter.Write(7);
            msbWriter.Write(msbNode.Pivot.X);
            msbWriter.Write(msbNode.Pivot.Y);
            msbWriter.Write(msbNode.Pivot.Z);

            // Elements
            msbWriter.Write(8);
            msbWriter.Write(msbNode.Position.X);
            msbWriter.Write(8);
            msbWriter.Write(msbNode.Position.Y);
            msbWriter.Write(8);
            msbWriter.Write(msbNode.Position.Z);
            msbWriter.Write(8);
            msbWriter.Write(msbNode.Rotation.X);
            msbWriter.Write(8);
            msbWriter.Write(msbNode.Rotation.Y);
            msbWriter.Write(8);
            msbWriter.Write(msbNode.Rotation.Z);

            // Attributes - Size
            msbWriter.Write(9);
            msbWriter.Write(msbNode.MsbAttributes.Count);

            // Attributes - Element
            for (int i= 0; i < msbNode.MsbAttributes.Count; i++)
            {
                WriteMsbAttributeToMsb(msbNode.MsbAttributes[i], msbWriter);
            }

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteMsbMeshToMsb(MsbMesh msbMesh, MsbScene msbScene, int id, BinaryWriter msbWriter)
        {
            msbWriter.Write(14);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            // ID
            msbWriter.Write(2);
            msbWriter.Write(id);

            // Parent ID
            msbWriter.Write(5);
            msbWriter.Write(GetIdFromElement(msbMesh.Parent, msbScene));

            // Type
            msbWriter.Write(6);
            msbWriter.Write(1);

            // Name
            msbWriter.Write(1);
            msbWriter.Write(msbMesh.Name.Length);
            msbWriter.Write(Encoding.Default.GetBytes(msbMesh.Name));

            // Pivot Position
            msbWriter.Write(7);
            msbWriter.Write(msbMesh.Pivot.X);
            msbWriter.Write(msbMesh.Pivot.Y);
            msbWriter.Write(msbMesh.Pivot.Z);

            // Elements
            msbWriter.Write(8);
            msbWriter.Write(msbMesh.Position.X);
            msbWriter.Write(8);
            msbWriter.Write(msbMesh.Position.Y);
            msbWriter.Write(8);
            msbWriter.Write(msbMesh.Position.Z);
            msbWriter.Write(8);
            msbWriter.Write(msbMesh.Rotation.X);
            msbWriter.Write(8);
            msbWriter.Write(msbMesh.Rotation.Y);
            msbWriter.Write(8);
            msbWriter.Write(msbMesh.Rotation.Z);

            // Attributes - Size
            msbWriter.Write(9);
            msbWriter.Write(msbMesh.MsbAttributes.Count);

            // Attributes - Element
            for (int i = 0; i < msbMesh.MsbAttributes.Count; i++)
            {
                WriteMsbAttributeToMsb(msbMesh.MsbAttributes[i], msbWriter);
            }

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteMsbBoneToMsb(MsbBone msbBone, MsbScene msbScene, int id, BinaryWriter msbWriter)
        {
            msbWriter.Write(16);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            // ID
            msbWriter.Write(2);
            msbWriter.Write(id);

            // Parent ID
            msbWriter.Write(5);
            msbWriter.Write(GetIdFromElement(msbBone.Parent, msbScene));

            // Type
            msbWriter.Write(6);
            msbWriter.Write(2);

            // Name
            msbWriter.Write(1);
            msbWriter.Write(msbBone.Name.Length);
            msbWriter.Write(Encoding.Default.GetBytes(msbBone.Name));

            // Pivot Position
            msbWriter.Write(7);
            msbWriter.Write(msbBone.Pivot.X);
            msbWriter.Write(msbBone.Pivot.Y);
            msbWriter.Write(msbBone.Pivot.Z);

            // Elements
            msbWriter.Write(8);
            msbWriter.Write(msbBone.Position.X);
            msbWriter.Write(8);
            msbWriter.Write(msbBone.Position.Y);
            msbWriter.Write(8);
            msbWriter.Write(msbBone.Position.Z);
            msbWriter.Write(8);
            msbWriter.Write(msbBone.Rotation.X);
            msbWriter.Write(8);
            msbWriter.Write(msbBone.Rotation.Y);
            msbWriter.Write(8);
            msbWriter.Write(msbBone.Rotation.Z);

            // Attributes - Size
            msbWriter.Write(9);
            msbWriter.Write(msbBone.MsbAttributes.Count);

            // Attributes - Element
            for (int i = 0; i < msbBone.MsbAttributes.Count; i++)
            {
                WriteMsbAttributeToMsb(msbBone.MsbAttributes[i], msbWriter);
            }

            // Influence Map Name
            msbWriter.Write(17);
            msbWriter.Write(msbBone.InfluenceMapName.Length);
            msbWriter.Write(Encoding.Default.GetBytes(msbBone.InfluenceMapName));

            // Rest Length
            msbWriter.Write(18);
            msbWriter.Write(msbBone.RestLength);

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteMsbAnimationToMsb(MsbAnimation msbAnimation, MsbScene msbScene, BinaryWriter msbWriter)
        {
            msbWriter.Write(20);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            // Name
            msbWriter.Write(1);
            msbWriter.Write(msbAnimation.Name.Length);
            msbWriter.Write(Encoding.Default.GetBytes(msbAnimation.Name));

            // Duration
            msbWriter.Write(21);
            msbWriter.Write(msbAnimation.Duration);

            // Node Motion Count
            msbWriter.Write(22);
            msbWriter.Write(msbAnimation.MsbMotions.Count);

            for (int i = 0; i < msbAnimation.MsbMotions.Count; i++)
            {
                var msbMotion = msbAnimation.MsbMotions[i];
                WriteMsbMotionToMsb(msbMotion, msbScene, msbWriter);
            }

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteMsbAttributeToMsb(MsbAttribute msbAttribute, BinaryWriter msbWriter)
        {
            msbWriter.Write(10);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            // Attribute Name
            msbWriter.Write(11);
            var attributeName = msbAttribute.AttributeName.ToString();
            msbWriter.Write(attributeName.Length);
            msbWriter.Write(Encoding.Default.GetBytes(attributeName));

            // Descriptor Name
            msbWriter.Write(12);
            msbWriter.Write(msbAttribute.DescriptorName.Length);
            msbWriter.Write(Encoding.Default.GetBytes(msbAttribute.DescriptorName));

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteMsbMotionToMsb(MsbMotion msbMotion, MsbScene msbScene, BinaryWriter msbWriter)
        {
            msbWriter.Write(23);
            msbWriter.Write(GetIdFromElement(msbMotion.MsbElement, msbScene));

            msbWriter.Write(24);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            WriteMsbChannelToMsb(msbMotion.MsbChannel1, msbWriter);
            WriteMsbChannelToMsb(msbMotion.MsbChannel2, msbWriter);
            WriteMsbChannelToMsb(msbMotion.MsbChannel3, msbWriter);
            WriteMsbChannelToMsb(msbMotion.MsbChannel4, msbWriter);
            WriteMsbChannelToMsb(msbMotion.MsbChannel5, msbWriter);
            WriteMsbChannelToMsb(msbMotion.MsbChannel6, msbWriter);

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteMsbChannelToMsb(IList<MsbKeyframe> channel, BinaryWriter msbWriter)
        {
            msbWriter.Write(25);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            // Keyframes - Size
            msbWriter.Write(26);
            msbWriter.Write(channel.Count);

            // Keyframes - Element
            for (int i = 0; i < channel.Count; i++)
            {
                WriteMsbKeyframeToMsb(channel[i], msbWriter);
            }

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteMsbKeyframeToMsb(MsbKeyframe msbKeyframe, BinaryWriter msbWriter)
        {
            msbWriter.Write(27);
            var pos = msbWriter.BaseStream.Position;
            msbWriter.Write(0);

            // Time
            msbWriter.Write(28);
            msbWriter.Write(msbKeyframe.Time);

            // Value
            msbWriter.Write(29);
            msbWriter.Write(msbKeyframe.Value);

            // Smoothing
            msbWriter.Write(30);
            msbWriter.Write(msbKeyframe.Smoothing);

            // Tension
            msbWriter.Write(31);
            msbWriter.Write(msbKeyframe.Tension);

            // Continuity
            msbWriter.Write(32);
            msbWriter.Write(msbKeyframe.Continuity);

            // Bias
            msbWriter.Write(33);
            msbWriter.Write(msbKeyframe.Bias);

            // Incoming Tangent
            msbWriter.Write(34);
            msbWriter.Write(msbKeyframe.IncomingTangent);

            // Outgoing Tangent
            msbWriter.Write(35);
            msbWriter.Write(msbKeyframe.OutgoingTangent);

            var blockLength = msbWriter.BaseStream.Position - pos - 4;
            msbWriter.BaseStream.Seek(pos, SeekOrigin.Begin);
            msbWriter.Write((int)blockLength);
            msbWriter.BaseStream.Seek(0, SeekOrigin.End);
        }

        private static void WriteEndingStringsToMsb(BinaryWriter msbWriter)
        {
            IList<string> endingStrings = [
                "Mesh Scene Data",
                "Name",
                "ID",
                "Nodes - Size",
                "Nodes - Element",
                "Parent ID",
                "Type",
                "Pivot Position",
                "Element",
                "Attributes - Size",
                "Attributes - Element",
                "AttributeName",
                "DescriptorName",
                "Meshes - Size",
                "Meshes - Element",
                "Bones - Size",
                "Bones - Element",
                "Influence Map Name",
                "Rest Length",
                "Animations - Size",
                "Animations - Element",
                "Duration",
                "Node Motion Count",
                "Node ID",
                "Motion",
                "Channel",
                "Keyframes - Size",
                "Keyframes - Element",
                "Time",
                "Value",
                "Smoothing",
                "Tension",
                "Continuity",
                "Bias",
                "Incoming Tangent",
                "Outgoing Tangent",
            ];
            msbWriter.Write(36);
            for (int i = 0; i < endingStrings.Count; i++)
            {
                var str = endingStrings[i];
                msbWriter.Write(str.Length);
                msbWriter.Write(Encoding.Default.GetBytes(str));
            }
        }

        #endregion

        #region Util methods

        private static AttributeName GetAttributeName(string attributeNameString)
        {
            if (EnumExtensions.TryGetValueFromDisplayName<AttributeName>(attributeNameString, out var attributeName))
                return attributeName;
            else
                throw new TPException($"The AttributeName '{attributeNameString}' is invalid.");
        }

        private static MsbElement? GetElementFromId(int id, MsbScene msbScene, IList<int> nodeIds, IList<int> meshIds, IList<int> boneIds)
        {
            if (id >= 0)
            {
                for (int i = 0; i < nodeIds.Count; i++)
                {
                    if (nodeIds[i] == id)
                    {
                        return msbScene.MsbNodes[i];
                    }
                }
                for (int i = 0; i < meshIds.Count; i++)
                {
                    if (meshIds[i] == id)
                    {
                        return msbScene.MsbMeshes[i];
                    }
                }
                for (int i = 0; i < boneIds.Count; i++)
                {
                    if (boneIds[i] == id)
                    {
                        return msbScene.MsbBones[i];
                    }
                }
            }
            return null;
        }

        private static int GetIdFromElement(MsbElement? msbElement, MsbScene msbScene)
        {
            if (msbElement != null)
            {
                for (int i = 0; i < msbScene.MsbNodes.Count; i++)
                {
                    var msbNode = msbScene.MsbNodes[i];
                    if (msbElement == msbNode)
                        return i;
                }
                for (int i = 0; i < msbScene.MsbMeshes.Count; i++)
                {
                    var msbMesh = msbScene.MsbMeshes[i];
                    if (msbElement == msbMesh)
                        return i + msbScene.MsbNodes.Count;
                }
                for (int i = 0; i < msbScene.MsbBones.Count; i++)
                {
                    var msbBone = msbScene.MsbBones[i];
                    if (msbElement == msbBone)
                        return i + msbScene.MsbNodes.Count + msbScene.MsbMeshes.Count;
                }
            }
            return -1;
        }

        #endregion
    }
}
