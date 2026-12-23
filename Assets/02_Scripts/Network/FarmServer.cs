using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// 서버 목록과 화면의 작물을 맞춘다. 목록에 새로 생긴 id는 등장, 없어진 id는 퇴장.
public class FarmServer : MonoBehaviour
{
    public string serverUrl = "https://farm.lhsdev.info";
    public float interval = 1f;
    public GameObject potatoPrefab;
    public GameObject sweetPotatoPrefab;
    public GameObject carrotPrefab;
    public Transform cropParent;
    public DayCycle dayCycle;
    public Field field;
    public FarmCamera farmCamera;

    public Dictionary<long, Crop>.ValueCollection Crops => crops.Values; // 화면에 있는 작물. 퇴장 중인 작물은 빠져 있다

    readonly Dictionary<long, Crop> crops = new();
    string adminKey;
    bool restored; // 처음 받은 목록은 원래 있던 작물이라 "방금 도착"으로 보이지 않는다
    float lastSuccess = -1f;
    float lastMilliseconds;
    string lastError = "아직 응답 없음";

    void Start()
    {
        adminKey = ReadAdminKey();
        StartCoroutine(Poll());
    }

    IEnumerator Poll()
    {
        var wait = new WaitForSeconds(interval);
        while (true)
        {
            yield return Sync();
            yield return wait; // 앞 요청이 끝난 뒤에 기다리므로 요청이 겹치지 않는다
        }
    }

    IEnumerator Sync()
    {
        using var request = UnityWebRequest.Get($"{serverUrl}/drawings");
        request.timeout = 10;
        float started = Time.realtimeSinceStartup;
        yield return request.SendWebRequest();
        lastMilliseconds = (Time.realtimeSinceStartup - started) * 1000f;

        // 실패를 빈 목록으로 다루면 와이파이가 잠깐 끊길 때 작물이 모두 퇴장한다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"목록 조회 실패: {request.error}");
            lastError = request.error;
            yield break;
        }
        GetDrawingsResponse response = null;
        try
        {
            response = JsonUtility.FromJson<GetDrawingsResponse>(request.downloadHandler.text);
        }
        catch (System.ArgumentException)
        {
            // 공유기 로그인 페이지처럼 JSON이 아닌 응답
        }
        if (response?.items == null)
        {
            Debug.LogWarning("목록이 JSON이 아님");
            lastError = "목록이 JSON이 아님";
            yield break;
        }
        lastSuccess = Time.realtimeSinceStartup;
        lastError = "";

        var ids = new HashSet<long>();
        foreach (var item in response.items)
        {
            ids.Add(item.id);
        }
        foreach (var id in new List<long>(crops.Keys))
        {
            if (!ids.Contains(id))
            {
                crops[id].Leave(); // 퇴장 연출이 끝나면 스스로 사라진다
                crops.Remove(id);
            }
        }

        foreach (var item in response.items)
        {
            if (!crops.ContainsKey(item.id))
            {
                yield return Spawn(item, restored);
            }
        }
        restored = true;
    }

    IEnumerator Spawn(DrawingItems item, bool fresh)
    {
        using var request = UnityWebRequest.Get($"{serverUrl}/drawings/{item.id}.png");
        request.timeout = 10;
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            yield break; // 다음 조회 때 다시 받는다
        }

        // 원본보다 작게 그려지므로 밉맵이 있어야 선이 매끄럽다.
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        if (!texture.LoadImage(request.downloadHandler.data, true))
        {
            Destroy(texture);
            yield break;
        }
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;
        texture.anisoLevel = 4;

        var prefab = item.crop switch
        {
            "sweetpotato" => sweetPotatoPrefab,
            "carrot" => carrotPrefab,
            _ => potatoPrefab,
        };
        Crop crop = Instantiate(prefab, cropParent).GetComponent<Crop>();
        crop.name = $"{item.crop}_{item.id}";
        // 방금 보낸 사람이 찾기 쉽게 앞쪽 빈자리에 내고 표시한다.
        Vector3 spot = fresh ? EmptySpot(Field.Front, Field.Front + 2f) : EmptySpot(Field.Front, Field.Back);
        crop.Appear(this, item.id, texture, spot, fresh);
        if (fresh)
        {
            farmCamera.Watch(crop.transform);
        }
        crops.Add(item.id, crop);
    }

    // 아무 자리나 몇 군데 골라, 화면에서 다른 작물과 가장 멀리 떨어져 보이는 곳.
    public Vector3 EmptySpot(float front, float back)
    {
        Vector3 best = Vector3.zero;
        float bestDistance = -1f;
        for (int i = 0; i < 24; i++)
        {
            float z = Random.Range(front, back);
            float edge = Field.EdgeAt(z) - 0.7f;
            Vector3 spot = new Vector3(Random.Range(-edge, edge), 0f, z);
            float nearest = float.MaxValue;
            foreach (var crop in crops.Values)
            {
                nearest = Mathf.Min(nearest, Vector2.Distance(Seen(spot), Seen(crop.transform.position)));
            }
            if (nearest > bestDistance)
            {
                best = spot;
                bestDistance = nearest;
            }
        }
        return best;
    }

    // 카메라에서 본 자리. 멀수록 촘촘해 보인다.
    Vector2 Seen(Vector3 position)
    {
        Vector3 from = position - farmCamera.transform.position;
        return new Vector2(from.x, from.y) / from.z;
    }

    // 운영자 상태 표시(F1)에 쓰는 글
    public string StatusText()
    {
        string connection = lastError == ""
            ? $"정상 ({Time.realtimeSinceStartup - lastSuccess:0}초 전, {lastMilliseconds:0}ms)"
            : $"실패: {lastError}" + (lastSuccess < 0f ? "" : $" (마지막 성공 {Time.realtimeSinceStartup - lastSuccess:0}초 전)");
        return $"서버  {serverUrl}\n"
            + $"연결  {connection}\n"
            + $"작물  {crops.Count}개\n"
            + $"삭제 키  {(adminKey == "" ? "없음 (admin-key.txt)" : "있음")}\n"
            + $"화면  {1f / Time.smoothDeltaTime:0} fps";
    }

    // 부적절한 그림은 보통 방금 올라온 것이다.
    public void DeleteNewest()
    {
        long newest = 0;
        foreach (var id in crops.Keys)
        {
            newest = System.Math.Max(newest, id);
        }
        if (newest != 0)
        {
            Delete(newest);
        }
    }

    // 운영자용. 성공하면 다음 조회 때 목록에서 빠지면서 퇴장한다.
    public void Delete(long id)
    {
        StartCoroutine(DeleteRequest(id));
    }

    IEnumerator DeleteRequest(long id)
    {
        if (adminKey == "")
        {
            Debug.LogWarning("admin-key.txt가 없어 삭제할 수 없음");
            yield break;
        }
        using var request = UnityWebRequest.Delete($"{serverUrl}/drawings/{id}");
        request.SetRequestHeader("x-admin-key", adminKey);
        request.timeout = 10;
        yield return request.SendWebRequest();
        Debug.Log($"삭제 {id}: {request.responseCode}"); // 204 성공, 403 키 틀림, 404 이미 없음
    }

    // 에디터는 프로젝트 폴더, 빌드는 실행 파일 옆의 admin-key.txt. 키는 git에 올리지 않는다.
    static string ReadAdminKey()
    {
        var path = Path.Combine(Application.dataPath, "..", "admin-key.txt");
        return File.Exists(path) ? File.ReadAllText(path).Trim() : "";
    }
}
