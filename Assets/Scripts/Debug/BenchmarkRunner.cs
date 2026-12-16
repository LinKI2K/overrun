using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 基准跑分器：一次 Play 连续跑多档敌人数，每档预热 + 采样，输出 CSV。
    /// 目的不是「玩」，是把 L0 的帧时与 GC 变成可复现的数字。
    /// 跑分期间玩家无敌、敌人血量拉满，保证采样区间内实体数量恒定。
    /// </summary>
    public class BenchmarkRunner : MonoBehaviour
    {
        [Header("跑分设置")]
        [SerializeField] bool autoRunOnPlay = true;
        [SerializeField] int[] enemyCounts = { 500, 1000, 2000 };
        [SerializeField] float warmupSeconds = 3f;
        [SerializeField] float sampleSeconds = 20f;
        [SerializeField] float spawnRadius = 12f;
        [SerializeField] string outputFileName = "bench.csv";
        [SerializeField] bool quitWhenDone = false;

        // 采样期只用预分配缓冲存原始值，格式化一律留到采样结束后。
        // 否则 string.Format + AppendLine 每帧的分配会被下一帧的 GC recorder 读走，污染数据。
        const int MaxFrames = 8192;
        readonly float[] _frameMsBuf = new float[MaxFrames];
        readonly float[] _behMsBuf = new float[MaxFrames];
        readonly float[] _renMsBuf = new float[MaxFrames];
        readonly float[] _gcBuf = new float[MaxFrames];
        readonly int[] _enemyBuf = new int[MaxFrames];

        void Start()
        {
            if (autoRunOnPlay) StartCoroutine(RunAll());
        }

        IEnumerator RunAll()
        {
            yield return null;
            yield return null;

            // 打包与编辑器都按真实帧时计，不受垂直同步限制
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            Debug.Log("[Bench] vsync=" + QualitySettings.vSyncCount
                      + " target=" + Application.targetFrameRate
                      + " refresh=" + Screen.currentResolution.refreshRateRatio.value);

            var gm = GameManager.I;
            if (gm == null || gm.Spawner == null || gm.Player == null)
            {
                Debug.LogError("[Bench] 场景引用缺失，跑分中止");
                yield break;
            }

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
            Directory.CreateDirectory(dir);
            string csvPath = Path.Combine(dir, outputFileName);

            var sb = new StringBuilder();
            sb.AppendLine("tier,frame,frameMs,behaviourMs,renderMs,gcBytes,enemies");

            foreach (int target in enemyCounts)
            {
                // 清场（走对象池，不能 Destroy，否则池里会留空引用）
                gm.Spawner.StopSpawning();
                gm.Spawner.ReleaseAll();
                gm.Weapon.ReleaseAll();
                yield return null;

                // 生成固定数量
                gm.Player.ResetPlayer();
                gm.Player.Invincible = true;
                for (int i = 0; i < target; i++)
                {
                    float ang = i * Mathf.PI * 2f / target;
                    var pos = new Vector3(Mathf.Cos(ang) * spawnRadius * 1.6f, Mathf.Sin(ang) * spawnRadius, 0f);
                    gm.Spawner.SpawnAt(pos);
                }
                var list = EntityRegistry.Enemies;
                for (int i = 0; i < list.Count; i++) list[i].Hp = 1e9f; // 打不死，数量恒定

                Debug.Log("[Bench] 档位 " + target + " 预热中");
                yield return new WaitForSeconds(warmupSeconds);

                var gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
                var gcFallback = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Alloc");
                var behRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "BehaviourUpdate");
                var renderRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Camera.Render");

                int frame = 0;
                float elapsed = 0f;
                while (elapsed < sampleSeconds && frame < MaxFrames)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;

                    // 只写托管数组，不在采样期做任何字符串/对象分配
                    _frameMsBuf[frame] = Time.unscaledDeltaTime * 1000f;
                    _behMsBuf[frame] = behRec.Valid ? behRec.LastValue / 1000000f : -1f;
                    _renMsBuf[frame] = renderRec.Valid ? renderRec.LastValue / 1000000f : -1f;
                    _gcBuf[frame] = gcRec.Valid ? gcRec.LastValue : (gcFallback.Valid ? gcFallback.LastValue : 0f);
                    _enemyBuf[frame] = Enemy.Alive;
                    frame++;
                }

                if (frame >= MaxFrames && elapsed < sampleSeconds)
                    Debug.LogWarning("[Bench] 采样达到缓冲上限 " + MaxFrames + " 帧，本档数据被截断");

                // 采样已经停止，此刻的格式化分配不会再进入任何 GC 读数
                for (int i = 0; i < frame; i++)
                {
                    sb.AppendLine(string.Format("{0},{1},{2:F3},{3:F3},{4:F3},{5:F0},{6}",
                        target, i, _frameMsBuf[i], _behMsBuf[i], _renMsBuf[i], _gcBuf[i], _enemyBuf[i]));
                }

                gcRec.Dispose();
                gcFallback.Dispose();
                behRec.Dispose();
                renderRec.Dispose();
                Debug.Log("[Bench] 档位 " + target + " 完成，采样帧数 " + frame);
            }

            File.WriteAllText(csvPath, sb.ToString());
            Debug.Log("[Bench] 全部完成 -> " + csvPath);

            if (quitWhenDone)
            {
                yield return new WaitForSeconds(1f);
                Application.Quit();
            }
        }
    }
}
