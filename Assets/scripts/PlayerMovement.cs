
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 4f;

    Animator anim;

    void Start()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        float move = 0;

        if (Input.GetKey(KeyCode.RightArrow))
            move = 1;

        if (Input.GetKey(KeyCode.LeftArrow))
            move = -1;

        transform.Translate(
            Vector3.right * move * speed * Time.deltaTime
        );

        anim.SetBool("Walking", move != 0);
    }
}
