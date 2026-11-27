using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Ocean Invaders/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Podstawowe informacje")]
    public string weaponName = "Podstawowe Dzia³ko";
    public Sprite weaponIcon;

    [Header("Parametry strzelania")]
    public GameObject projectilePrefab;
    [Tooltip("Liczba strza³ów na sekundê")]
    public float fireRate = 4f;
    public int damage = 10;
    public float projectileSpeed = 12f;

    [Header("Wielostrza³ i rozrzut")]
    [Min(1)]
    public int projectileCount = 1;
    [Tooltip("£¹czny k¹t rozrzutu w stopniach przy wiêcej ni¿ 1 pocisku")]
    public float spreadAngle = 0f;

    [Header("Audio")]
    public AudioClip shootSound;
}