
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 4f;
    public float minX = -15f;
    public float maxX = 15f;

    [Header("Character")]
    public Transform characterModel;

    private Animator anim;
    private bool facingRight = true;

    void Start()
    {
        anim = characterModel.GetComponent<Animator>();

        if (anim == null)
        {
            Debug.LogError("Animator not found on Character Model!");
        }
    }

    void Update()
    {
        float move = 0f;

        // Get movement input
        if (Input.GetKey(KeyCode.RightArrow))
            move = 1f;
        else if (Input.GetKey(KeyCode.LeftArrow))
            move = -1f;

        // Update animation
        if (anim != null)
        {
            anim.SetBool("Walking", move != 0f);
        }

        // Change character direction
        if (move > 0 && !facingRight)
        {
            Flip();
        }
        else if (move < 0 && facingRight)
        {
            Flip();
        }

        // Move player within boundaries
        Vector3 position = transform.position;

        position.x += move * speed * Time.deltaTime;
        position.x = Mathf.Clamp(position.x, minX, maxX);

        transform.position = position;
    }

    void Flip()
    {
        facingRight = !facingRight;

        characterModel.Rotate(0f, 180f, 0f);
    }
}

