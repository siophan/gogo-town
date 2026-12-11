using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace GGT.Recovery.Rendering {
    // Test tool, not part of the game: records the Game view (3D + overlay UI) as numbered JPGs
    // plus a timing list, so a walkthrough can be turned into a video with ffmpeg:
    //   ffmpeg -f concat -safe 0 -i <dir>/frames.txt -vsync vfr -pix_fmt yuv420p out.mp4
    // Start/stop from execute_code: GameViewFrameRecorder.Begin("<abs dir>", 30) / .End().
    // Frames are captured at end of frame (at most `fps` per second) and encoded on a worker
    // thread so the game keeps running at normal speed; real time stamps keep playback speed right.
    public class GameViewFrameRecorder : MonoBehaviour {
        static GameViewFrameRecorder s_instance;

        string m_dir;
        float m_interval;
        float m_start;
        float m_last = -1f;
        int m_count;
        readonly List<float> m_times = new List<float>();
        readonly Queue<(int index, byte[] data, int w, int h, GraphicsFormat fmt)> m_queue =
            new Queue<(int, byte[], int, int, GraphicsFormat)>();
        Thread m_worker;
        volatile bool m_stop;

        public static bool IsRecording => s_instance != null;
        public static int FrameCount => s_instance != null ? s_instance.m_count : 0;

        public static string Begin(string dir, int fps = 30) {
            if (s_instance != null) return "already recording to " + s_instance.m_dir;
            Directory.CreateDirectory(dir);
            var go = new GameObject("[Recovery] GameViewFrameRecorder");
            DontDestroyOnLoad(go);
            var r = go.AddComponent<GameViewFrameRecorder>();
            r.m_dir = dir;
            r.m_interval = 1f / Mathf.Max(1, fps);
            r.m_start = Time.realtimeSinceStartup;
            r.m_worker = new Thread(r.WorkerLoop) { IsBackground = true, Name = "FrameRecorderEncode" };
            r.m_worker.Start();
            s_instance = r;
            return "recording to " + dir;
        }

        public static string End() {
            var r = s_instance;
            if (r == null) return "not recording";
            s_instance = null;
            r.m_stop = true;
            r.m_worker.Join(60000);
            r.WriteConcatList();
            int n = r.m_count;
            Destroy(r.gameObject);
            return "frames=" + n + " dir=" + r.m_dir;
        }

        void Start() => StartCoroutine(CaptureLoop());

        IEnumerator CaptureLoop() {
            var eof = new WaitForEndOfFrame();
            while (true) {
                yield return eof;
                if (s_instance != this) yield break;
                float now = Time.realtimeSinceStartup;
                if (m_last >= 0f && now - m_last < m_interval * 0.95f) continue;
                m_last = now;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                var data = tex.GetRawTextureData<byte>().ToArray();
                var item = (m_count, data, tex.width, tex.height, tex.graphicsFormat);
                Destroy(tex);
                lock (m_queue) m_queue.Enqueue(item);
                m_times.Add(now - m_start);
                m_count++;
            }
        }

        void WorkerLoop() {
            while (true) {
                (int index, byte[] data, int w, int h, GraphicsFormat fmt) item;
                bool have;
                lock (m_queue) {
                    have = m_queue.Count > 0;
                    item = have ? m_queue.Dequeue() : default;
                }
                if (!have) {
                    if (m_stop) return;
                    Thread.Sleep(5);
                    continue;
                }
                var jpg = ImageConversion.EncodeArrayToJPG(item.data, item.fmt, (uint)item.w, (uint)item.h, 0, 90);
                File.WriteAllBytes(Path.Combine(m_dir, $"f{item.index:D6}.jpg"), jpg);
            }
        }

        void WriteConcatList() {
            var sb = new StringBuilder();
            for (int i = 0; i < m_times.Count; i++) {
                float dur = i + 1 < m_times.Count ? m_times[i + 1] - m_times[i] : m_interval;
                sb.Append("file 'f").Append(i.ToString("D6")).Append(".jpg'\n");
                sb.Append("duration ").Append(dur.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            }
            if (m_times.Count > 0) sb.Append("file 'f").Append((m_times.Count - 1).ToString("D6")).Append(".jpg'\n");
            File.WriteAllText(Path.Combine(m_dir, "frames.txt"), sb.ToString());
        }

        void OnDestroy() {
            if (s_instance == this) { s_instance = null; m_stop = true; WriteConcatList(); }
        }
    }
}
