# Wild_Craft_RPG 게임을 유니티로 설명하기

## 해석하는 기준. 클래스 이름으로 무슨 기능을 하는 역할인지 정의하기.



| 분류 | 클래스 이름 | 주요 역할 |
| :--- | :--- | :--- |
| 매니저 (Singleton) | `GameManager` | MonoBehaviour 기능을 물려받은 게임을 관리하는 기능이다. |
| 매니저 | `ZoneManager` | MonoBehaviour 기능을 물려받은 지역을 관리하는 기능이다.|
| 매니저 | `UIManager` | MonoBehaviour 기능을 물려받은 UI를 관리하는 기능이다. |
| 플레이어 | `PlayerController` | MonoBehaviour 기능을 물려받은 플레이어를 조작하는 기능이다. |
| 플레이어 | `PlayerStats` | MonoBehaviour 기능을 물려받은 플레이어의 스탯을 관리하는 기능이다.|
| 전투/육성 | `SkillSystem` | MonoBehaviour 기능을 물려받은 스킬을 관리하는 기능이다.|
| 몬스터 | `EnemyAI` | MonoBehaviour 기능을 물려받은 야생동물을 움직이게하는 기능이다. |
| 상호작용 오브젝트 | `Chest` | MonoBehaviour 기능을 물려받은 상자와 관련된 기능이다.|
| 아이템/제작 | `InventoryManager` | MonoBehaviour 기능을 물려받은 인벤토리를 관리하는 기능이다. |
| 데이터 (`ScriptableObject`) | `RecipeData` |  |
| 데이터 (`ScriptableObject`) | `ZoneData` |  |