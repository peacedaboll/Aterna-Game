using UnityEngine;

public class DestructibleWall : MonoBehaviour
{
    public void DestroyWall()
    {
        Debug.Log("БАБАХ! Стена разрушена!");

        // Здесь позже можно добавить эффект взрыва или партиклы

        // Уничтожаем саму стену
        Destroy(gameObject);
    }
}