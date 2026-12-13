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
                // 清场
                gm.Spawner.StopSpawning();
                foreach (var e in FindObjectsOfType<Enemy>()) Destroy(e.gameObject);
                foreach (var b in FindObjectsOfType<Bullet>()) Destroy(b.gameObject);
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
                foreach (var e in FindObjectsOfType<Enemy>()) e.Hp = 1e9f; // 打不死，数量恒定

                Debug.Log("[Bench] 档位 " + target + " 预热中");
                yield return new WaitForSeconds(warmupSeconds);

                var gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
                var gcFallback = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Alloc");
                var behRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "BehaviourUpdate");
                var renderRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Camera.Render");

                int frame = 0;
                float elapsed = 0f;
                while (elapsed < sampleSeconds)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;

                    float ms = Time.unscaledDeltaTime * 1000f;
                    float behMs = behRec.Valid ? behRec.LastValue / 1000000f : -1f;
                    float renMs = renderRec.Valid ? renderRec.LastValue / 1000000f : -1f;
                    float gc = gcRec.Valid ? gcRec.LastValue : (gcFallback.Valid ? gcFallback.LastValue : 0f);

                    sb.AppendLine(string.Format("{0},{1},{2:F3},{3:F3},{4:F3},{5:F0},{6}",
                        target, frame, ms, behMs, renMs, gc, Enemy.Alive));
                    frame++;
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
