namespace FleetDispatch.Domain.Model.ValueObjects;

public enum VehicleStatus
{
    Available,              // Вільний
    Reserved,               // Заброньований
    InTransit,              // У рейсі
    AwaitingReturnCheck,    // Очікує контрольного огляду повернення
    UnderDefectsInspection  // На дефектовці
}

public enum VehicleSpecialization
{
    AerialPlatform,         // Автовишка (АГП)
    MobileLab,              // Електротехнічна лабораторія
    CrewVan                 // Бригадний фургон
}

public enum DispatchPriority
{
    Planned,                // Плановий виїзд
    Emergency               // Критична аварія
}

public enum WaybillStatus
{
    Open,                   // Відкритий
    ClosedCleanly,          // Закритий без зауважень
    ClosedWithDamage        // Закритий з актом пошкоджень
}

public enum Role
{
    Dispatcher,             // Диспетчер автопарку
    CrewForeman,            // Бригадир
    GridDispatcher,         // Диспетчер енергомереж (ОДС)
    MedWorker,              // Медичний працівник
    Mechanic                // Контрольний механік
}