using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

// 서버 목록과 화면의 작물을 맞춘다. 목록에 새로 생긴 id는 등장, 없어진 id는 퇴장.
public class FarmServer : MonoBehaviour
{
    public string serverUrl = "https://farm.lhsdev.info";
    public float interval = 1f;
    public GameObject potatoPrefab;
    public GameObject sweetPotatoPrefab;
    public Transform cropParent;

    readonly Dictionary<long, GameObject> crops = new();
    string adminKey;

    void Start()
    {
        adminKey = ReadAdminKey();
        StartCoroutine(PollGetDrawings());
    }

    IEnumerator PollGetDrawings()
    {
        var wait = new WaitForSeconds(interval);
        while (true)
        {
            yield return GetDrawings();
            yield return wait; // 앞 요청이 끝난 뒤에 기다리므로 요청이 겹치지 않는다
        }
    }

    IEnumerator GetDrawings()
    {
        using var request = UnityWebRequest.Get($"{serverUrl}/drawings");
        request.timeout = 10;
        yield return request.SendWebRequest();

        // 실패를 빈 목록으로 다루면 와이파이가 잠깐 끊길 때 작물이 모두 퇴장한다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"목록 조회 실패: {request.error}");
            yield break;
        }
        print($"GetDrawings: {request.downloadHandler.text}");
        GetDrawingsResponse response = null;
        try
        {
            response = JsonUtility.FromJson<GetDrawingsResponse>(request.downloadHandler.text);
        }
        catch (System.ArgumentException) { } // 공유기 로그인 페이지처럼 JSON이 아닌 응답
        if (response?.items == null)
        {
            Debug.LogWarning("목록이 JSON이 아님");
            yield break;
        }

        var ids = new HashSet<long>();
        foreach (var item in response.items) ids.Add(item.id);
        foreach (var id in new List<long>(crops.Keys))
        {
            if (!ids.Contains(id)) Leave(id);
        }

        foreach (var item in response.items)
        {
            if (!crops.ContainsKey(item.id))
            {
                yield return Spawn(item);
            }
        }
    }

    IEnumerator Spawn(DrawingItems item)
    {
        using var request = UnityWebRequest.Get($"{serverUrl}/drawings/{item.id}.png");
        request.timeout = 10;
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            yield break; // 다음 조회 때 다시 받는다
        }

        // 원본보다 훨씬 작게 그려지므로 밉맵이 있어야 테두리가 매끄럽다.
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        if (!texture.LoadImage(request.downloadHandler.data, true))
        {
            Destroy(texture);
            yield break;
        }
        texture.wrapMode = TextureWrapMode.Clamp;
        var sprite = Sprite.Create(texture, 
            new Rect(0, 0, texture.width, texture.height), 
            new Vector2(0.5f, 0.5f), 500f, 0, SpriteMeshType.FullRect);

        var crop = Instantiate(item.crop == "sweetpotato" ? sweetPotatoPrefab : potatoPrefab, cropParent);
        crop.name = $"{item.crop}_{item.id}";
        crop.transform.Find("Body").GetComponent<SpriteRenderer>().sprite = sprite;
        Place(crop, new Vector2(Random.Range(-8f, 8f), Random.Range(-4.5f, -1.2f)));
        // TODO 등장: DirtMound를 띄우고 땅에서 솟아오르게
        // TODO 돌아다니기와 굴러가기는 작물 프리팹의 스크립트에서
        crops.Add(item.id, crop);
    }

    // 아래쪽일수록 크고 앞에 그린다. 작물이 움직이면 y가 바뀔 때마다 다시 맞춰야 한다.
    void Place(GameObject crop, Vector2 ground)
    {
        crop.transform.position = ground;
        crop.transform.localScale = Vector3.one * (0.27f - 0.175f * ground.y);
        crop.GetComponent<SortingGroup>().sortingOrder = Mathf.RoundToInt(-ground.y * 100);
    }

    void Leave(long id)
    {
        var crop = crops[id];
        crops.Remove(id);
        // TODO 퇴장 연출이 끝난 뒤에 지우기
        var sprite = crop.transform.Find("Body").GetComponent<SpriteRenderer>().sprite;
        Destroy(crop);
        Destroy(sprite.texture); // 오래 켜 두는 전시라 지우지 않으면 메모리가 계속 쌓인다
        Destroy(sprite);
    }

    // 운영자용. 성공하면 다음 조회 때 목록에서 빠지면서 퇴장한다.
    // TODO 어떤 작물을 지울지 고르는 키 입력
    public void Delete(long id) => StartCoroutine(DeleteRequest(id));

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
