using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;

public class Chute_bouchon : MonoBehaviour
{
    [SerializeField] Transform Bouchon;
    [SerializeField] KeyCode Touche = KeyCode.Space;
    [SerializeField] float vitesseInitiale = 0f;
    [SerializeField] float acceleration = 9.81f;
    float vitesseActuelle;
    float timer = 0f;
    bool chute = true;

    void Start()
    {
        vitesseActuelle = vitesseInitiale;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            chute = false;
            timer = 0f;
        }

        if (timer < 5.0f && chute)
        {
            vitesseActuelle += acceleration * Time.deltaTime;

            Bouchon.Translate(Vector3.down * vitesseActuelle * Time.deltaTime, Space.World);

            timer += Time.deltaTime;
        }
    }
}


