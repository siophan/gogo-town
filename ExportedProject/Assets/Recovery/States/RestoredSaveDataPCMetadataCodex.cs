using System;
using System.IO;
using System.Reflection;
using Core.Platform;
using Core.Platform.PC;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveDataPCMetadataCodex
    {
        private const string TargetType = "Core.Platform.PC.SaveDataPC";

        private static string GetMagicSignature()
        {
            // Preserve the native field load instead of Mono's readonly string folding.
            return (string)typeof(SerializationVersion).GetField(nameof(SerializationVersion.MagicSignature), BindingFlags.Public | BindingFlags.Static).GetValue(null);
        }

        [Restores(TargetType, "LoadMetaDataAsync")]
        public static void LoadMetaDataAsync(SaveDataPC self, string filename, TownProfileInfo profile, Action<SaveErrorCode, byte[]> onFailed, Action<byte[], Texture2D> onSuccess)
        {
            string path = RestoredSaveDataPCGenericCodex.GetFullPath(self, filename, profile);
            LoadMetaDataPath(self, path, onFailed, onSuccess);
        }

        [Restores(TargetType, "LoadMetaDataAsync")]
        public static void LoadMetaDataPath(SaveDataPC self, string path, Action<SaveErrorCode, byte[]> onFailed, Action<byte[], Texture2D> onSuccess)
        {
            if (!File.Exists(path))
            {
                onFailed?.Invoke(SaveErrorCode.Error_File_Not_Found, null);
                return;
            }

            byte[] metadata = null;
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read, 4096, FileOptions.None))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadString() == GetMagicSignature())
                    {
                        int version = reader.ReadInt32();
                        SerializationManager.Instance.SetReadVersion(version);
                        int metadataLength = reader.ReadInt32();
                        if (metadataLength > 0)
                        {
                            metadata = reader.ReadBytes(metadataLength);
                        }

                        int releaseMode = 0;
                        string buildVersion = string.Empty;
                        if (version >= 23)
                        {
                            releaseMode = reader.ReadInt32();
                            buildVersion = reader.ReadString();
                        }

                        SerializationManager.Instance.SetReadReleaseMode(releaseMode);
                        SerializationManager.Instance.SetBuildVersion(buildVersion);
                        if (!SerializationVersion.IsValidVersion(version, releaseMode))
                        {
                            onFailed?.Invoke(SaveErrorCode.Error_Invalid_Version, metadata);
                        }
                        else
                        {
                            Texture2D icon = null;
                            int iconLength = reader.ReadInt32();
                            if (iconLength > 0)
                            {
                                byte[] image = reader.ReadBytes(iconLength);
                                icon = new Texture2D(2, 2, TextureFormat.RGB24, false);
                                ImageConversion.LoadImage(icon, image);
                            }

                            int payloadLength = reader.ReadInt32();
                            stream.Seek(payloadLength, SeekOrigin.Current);
                            onSuccess?.Invoke(metadata, icon);
                        }
                    }
                }
            }
            catch
            {
                onFailed?.Invoke(SaveErrorCode.Error_Corrupted, metadata);
            }
        }
    }
}
