using System;
using UnityEngine;
using UnityEngine.Events;

public class EnergySystem : MonoBehaviour
{
    private static EnergySystem instance;
    public static EnergySystem Instance => instance;
    
    private const int MAX_ENERGY = 100;
    private const int ENERGY_PER_MATCH = 10;
    private const int ENERGY_REGEN_AMOUNT = 1;
    private const float ENERGY_REGEN_INTERVAL = 60f;
    
    private int currentEnergy;
    private float regenTimer;
    
    public UnityEvent<int> OnEnergyChanged = new UnityEvent<int>();
    
    public int CurrentEnergy => currentEnergy;
    public int MaxEnergy => MAX_ENERGY;
    public bool HasEnoughEnergyForMatch => currentEnergy >= ENERGY_PER_MATCH;
    
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        instance = this;
        DontDestroyOnLoad(gameObject);
        
        LoadEnergy();
    }
    
    private void Update()
    {
        if (currentEnergy < MAX_ENERGY)
        {
            regenTimer += Time.deltaTime;
            
            if (regenTimer >= ENERGY_REGEN_INTERVAL)
            {
                RegenerateEnergy();
                regenTimer = 0f;
            }
        }
    }
    
    private void LoadEnergy()
    {
        currentEnergy = PlayerPrefs.GetInt("PlayerEnergy", MAX_ENERGY);
        OnEnergyChanged?.Invoke(currentEnergy);
    }
    
    private void SaveEnergy()
    {
        PlayerPrefs.SetInt("PlayerEnergy", currentEnergy);
        PlayerPrefs.Save();
    }
    
    private void RegenerateEnergy()
    {
        if (currentEnergy < MAX_ENERGY)
        {
            currentEnergy = Mathf.Min(currentEnergy + ENERGY_REGEN_AMOUNT, MAX_ENERGY);
            SaveEnergy();
            OnEnergyChanged?.Invoke(currentEnergy);
            Debug.Log($"<color=cyan>Energy regenerated: {currentEnergy}/{MAX_ENERGY}</color>");
        }
    }
    
    public bool TryConsumeEnergy()
    {
        if (currentEnergy >= ENERGY_PER_MATCH)
        {
            currentEnergy -= ENERGY_PER_MATCH;
            SaveEnergy();
            OnEnergyChanged?.Invoke(currentEnergy);
            Debug.Log($"<color=yellow>Energy consumed: {currentEnergy}/{MAX_ENERGY}</color>");
            return true;
        }
        
        Debug.LogWarning("Not enough energy!");
        return false;
    }
    
    public void AddEnergy(int amount)
    {
        currentEnergy = Mathf.Min(currentEnergy + amount, MAX_ENERGY);
        SaveEnergy();
        OnEnergyChanged?.Invoke(currentEnergy);
    }
    
    public float GetRegenProgress()
    {
        return regenTimer / ENERGY_REGEN_INTERVAL;
    }
    
    public float GetTimeUntilNextRegen()
    {
        return ENERGY_REGEN_INTERVAL - regenTimer;
    }
}
