using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;

public class CharactersManager : MonoBehaviour
{
    // シーン内の全キャラクターを保持するリスト
    public List<Character> characters = new List<Character>();

    // キャラクターが生成されたら、このメソッドで登録する
    public void RegisterCharacter(Character c)
    {
        if (characters == null) characters = new List<Character>();
        if (!characters.Contains(c))
        {
            characters.Add(c);
        }
    }

    public Character GetCharacter(Vector2Int pos)
    {
        if (characters == null) return null;

        foreach (var character in characters)
        {
            if (character != null && character.position == pos)
            {
                return character;
            }
        }
        return null;
    }

    public void RemoveCharacter(Vector2Int pos)
    {
        Character target = GetCharacter(pos);
        if (target != null) 
        {
            characters.Remove(target);
            // 念のためGameObjectもここで破壊・非表示にするなら記述
            // target.gameObject.SetActive(false); // Character側でやってるなら不要
        }
    }
}