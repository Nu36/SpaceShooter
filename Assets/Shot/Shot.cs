using UnityEngine;

public class Shot : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float lifeTime = 5f;
    [SerializeField] private int damage = 1;

    public int Damage { get { return damage; } }

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.position += transform.up * Time.deltaTime * speed;
    }

    public void Consume()
    {
        Destroy(gameObject);
    }
}
