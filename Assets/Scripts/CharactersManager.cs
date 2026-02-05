using System.Collections.Generic;
using UnityEngine;

public class CharactersManager : MonoBehaviour
{
    public static CharactersManager Instance { get; private set; }
    public List<Character> characters = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // もしシーン再生成や階層移動で残したいならON（不要ならコメントアウトでOK）
        // DontDestroyOnLoad(gameObject);

        Debug.Log($"[CM Awake] this={GetInstanceID()}");
    }

    public void AddCharacter(Character c)
    {
        if (c == null) return;
        if (!characters.Contains(c)) characters.Add(c);
    }


    public void RemoveDead()
    {
        characters.RemoveAll(c => c == null || c.IsDead);
    }

    public Character GetCharacter(Vector2Int pos)
    {
        return characters.Find(c => c != null && c.position == pos && !c.IsDead);
    }
    public void ClearEnemiesOnly()
    {
        for (int i = characters.Count - 1; i >= 0; i--)
        {
            var c = characters[i];
            if (c == null) { characters.RemoveAt(i); continue; }

            if (c.isEnemy)
            {
                Destroy(c.gameObject);
                characters.RemoveAt(i);
            }
        }
    }

}
