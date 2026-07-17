using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class WeaponManager : MonoBehaviour
{
    [SerializeField] private TPSWeapon tPSWeapon;
    [SerializeField] private WeaponData[] weaponSettingDataArray;
    [SerializeField] private AudioSource weaponEquipSource;
    [SerializeField] private AudioResource weaponEquipAudio;

    private void Start()
    {
        SwitchToWeapon(WeaponName.PrimaryWeapon);
    }

    public enum WeaponName
    {
        PrimaryWeapon = 0,
        SecondaryWeapon = 1,
        TertiaryWeapon = 2
    }

    public enum WeaponType
    {
        Single,
        Auto,
        Burst
    }

    [System.Serializable]
    public class WeaponData
    {
        public string weaponName;
        public WeaponName weaponTypeEnum;
        public WeaponType weaponType;
        public Transform muzzlePos;

        [Header("Weapon Prefabs")]
        public GameObject[] weaponPrefabs;
        public int weaponIndex;

        [Header("Combat Settings")]
        public int bulletAmount = 1;
        public float fireRate = 0.1f;
        public float shootAngle = 5f;
        public float bulletDamage = 10f;
        public float recoilMagnitude = 0.1f;

        [Header("Reload Settings")]
        public bool usesMagazine = true;
        public int magazineSize = 30;
        public float reloadTime = 2.5f;

        [Header("Audio")]
        public AudioResource shootAudio;
        public AudioResource weaponMagInAudio;

        [Header("Animation")]
        public AnimatorOverrideController animatorOverride;
        public bool pumpWeapon;
    }

    public void SwitchToWeapon(WeaponName weaponName)
    {
        WeaponData weaponData = GetWeaponData(weaponName);
        if (weaponData == null) return;

        // Apply weapon settings
        tPSWeapon.muzzle = weaponData.muzzlePos;
        tPSWeapon.bulletAmount = weaponData.bulletAmount;
        tPSWeapon.weaponType = weaponData.weaponType;
        tPSWeapon.spreadAngle = weaponData.shootAngle;
        tPSWeapon.fireRate = weaponData.fireRate;
        tPSWeapon.recoilMagnitude = weaponData.recoilMagnitude;
        tPSWeapon.bulletDamage = weaponData.bulletDamage;
        tPSWeapon.weaponMagInAudio = weaponData.weaponMagInAudio;
        tPSWeapon.requiresPump = weaponData.pumpWeapon;

        tPSWeapon.usesMagazine = weaponData.usesMagazine;
        tPSWeapon.magazineSize = weaponData.magazineSize;
        tPSWeapon.reloadDuration = weaponData.reloadTime;

        // Update animator
        if (tPSWeapon.animator != null && weaponData.animatorOverride != null)
        {
            tPSWeapon.animator.runtimeAnimatorController = weaponData.animatorOverride;
        }

        // Handle weapon visibility
        foreach (GameObject weapon in weaponData.weaponPrefabs)
        {
            weapon.SetActive(false);
        }

        if (weaponData.weaponIndex >= 0 && weaponData.weaponIndex < weaponData.weaponPrefabs.Length)
        {
            weaponData.weaponPrefabs[weaponData.weaponIndex].SetActive(true);
        }

        // Apply reload settings
        int currentAmmo = tPSWeapon.ApplyWeaponReloadSettings(weaponData, weaponData.weaponTypeEnum);
        if (currentAmmo > 0)
        {
            tPSWeapon.animator?.SetTrigger("ResetReloadToIdel");
        }

        // Play equip sound
        if (weaponEquipSource != null && weaponEquipAudio != null)
        {
            weaponEquipSource.resource = weaponEquipAudio;
            weaponEquipSource.Play();
        }
    }

    private WeaponData GetWeaponData(WeaponName weaponName)
    {
        foreach (WeaponData data in weaponSettingDataArray)
        {
            if (data.weaponTypeEnum == weaponName)
                return data;
        }
        return null;
    }

    public int GetWeaponCount()
    {
        return weaponSettingDataArray.Length;
    }
}