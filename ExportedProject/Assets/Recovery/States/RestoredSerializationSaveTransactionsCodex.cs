using System;
using System.Threading;
using Core.Platform;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSerializationSaveTransactionsCodex
    {
        private const string ManagerType = "Core.Serialization.SerializationManager";

        [Restores(ManagerType, "SaveAsync")]
        public static void SaveAsync(SerializationManager self, string filename, TownProfileInfo profile, byte[] metadata, Texture2D icon, Action<bool> onFailed, Action onSuccess)
        {
            SerializerWrite writer = self.DetachSaveWriter(out byte[] buffer, out int length);
            byte[] image = ImageConversion.EncodeToPNG(icon);
            if (SerializationManager.__f_m_saveLoad(self) == null)
            {
                self.ReleaseWriter(writer);
            }
            else
            {
                var thread = new Thread(() =>
                {
                    try
                    {
                        SerializationManager.__f_m_saveLoad(self).SaveAsync(filename, profile, metadata, buffer, length, image,
                            displayMessage => UnityMainThreadDispatcher.Enqueue(() => onFailed(displayMessage)),
                            () => UnityMainThreadDispatcher.Enqueue(onSuccess));
                    }
                    catch
                    {
                        UnityMainThreadDispatcher.Enqueue(() => onFailed(true));
                    }
                    finally
                    {
                        self.ReleaseWriter(writer);
                    }
                });
                thread.Name = "SaveWorker";
                thread.Priority = System.Threading.ThreadPriority.Lowest;
                thread.IsBackground = true;
                thread.Start();
            }

            self.Clear();
        }

        [Restores(ManagerType, "SaveGenericAsync")]
        public static void SaveGenericAsync(SerializationManager self, string filename, TownProfileInfo profile, Serializer data, Action<bool> onFailed, Action onSuccess)
        {
            if (SerializationManager.__f_m_saveLoad(self) != null)
            {
                IPlatformSaveLoad platform = SerializationManager.__f_m_saveLoad(self);
                byte[] bytes = data.MemoryStream.ToArray();
                platform.SaveGenericAsync(filename, profile, bytes, onFailed, onSuccess);
            }
        }

        [Restores(ManagerType, "LoadGenericAsync")]
        public static void LoadGenericAsync(SerializationManager self, string filename, TownProfileInfo profile, Action onFailed, Action<byte[]> onSuccess)
        {
            if (SerializationManager.__f_m_saveLoad(self) != null)
            {
                SerializationManager.__f_m_saveLoad(self).LoadGenericAsync(filename, profile, onFailed, onSuccess);
            }
        }

        [Restores(ManagerType, "LoadMetaDataAsync")]
        public static void LoadMetaDataAsync(SerializationManager self, string filename, TownProfileInfo profile, Action<SaveErrorCode, byte[]> onFailed, Action<byte[], Texture2D> onSuccess)
        {
            if (SerializationManager.__f_m_saveLoad(self) != null)
            {
                SerializationManager.__f_m_saveLoad(self).LoadMetaDataAsync(filename, profile, onFailed, onSuccess);
            }
        }

        [Restores(ManagerType, "OnFinishLoad")]
        public static void OnFinishLoad(SerializationManager self)
        {
            self.Clear();
        }
    }
}
