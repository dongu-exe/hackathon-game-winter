# Зимнее оформление игровых локаций

Модели хранятся в [каталоге дополнений](../../SourceAssets/models/Details/catalog.json).
Координаты заданы в метрах относительно начала каждой существующей сцены. Размеры
декора, высоты светильников и расположение проходов подобраны под игровой маршрут.
Это художественная реконструкция. Фотографии и фрагменты карт в игру не включены.

## Ориентиры

- **Донбасс Арена**. [Фотографии проекта ARUP](https://www.archilovers.com/projects/58724/donbass-arena.html),
  [описание южной аллеи](https://donjetsk.com/main/30864-stadion-donbass-arena.html)
  и [карта стадиона](https://zabytki.in.ua/service/ru/location/object/28).
  В оформлении использованы ритм остекления, световой контур кровли, аллея звёзд,
  магазин и кафе. В игре вывески на русском языке.
- **Югорский парк**. [Фотографии стада и мощения](https://sdelanounas.ru/blogs/175673/),
  [открытие парка](https://dan-news.ru/obschestvo/glavy-dnr-i-jugry-otkryli-novyj-park-v-makeevke/)
  и [район вокзала на карте](https://mapcarta.com/N1348507258).
  Аллея с северным орнаментом, зимнее освещение и лавка относятся к игровой версии.
  Геометрия площадки выровнена у ног стада. Высота взрослой модели 3,83 м,
  масштаб подвижного мамонтёнка 0,42. Изображения мамонта в исходных кадрах
  персонажей нет.
- **Цирк «Космос»**. [Архивные фотографии](https://modernism.in.ua/cosmos-circus/),
  [зимний вид](https://dan-news.ru/obschestvo/doneckij-cirk-kosmos-za-god-posetili-svyshe-70-tysyach-zritelej-direktor/)
  и [карта здания](https://mapcarta.com/W103885066).
  Сохранены цилиндрический объём, шаг окон и широкий вход. По игровому заданию
  фасад и крыша оставлены без вывесок.
- **Площадь Ленина**. [Праздничная иллюминация](https://dan-news.ru/foto/foto-smotrite-kak-zasijalo-v-donecke-vkljuchili-novogodnjuju-illjuminaciju/),
  [снежинки над аллеей](https://pikabu.ru/story/vechernyaya_ploshchad_lenina_v_donetske_12110375)
  и [окружение памятника](https://mapcarta.com/N673223203).
  Световые подвески смещены от оси обзора ёлки. Проход для хоровода оставлен свободным.

## Обновление

1. Запустить `python scripts/models/build_winter_details.py` и `python scripts/sync_assets.py`.
2. В Unity выполнить **Game Hackathon → Build winter location details**. Команда
   создаёт префабы с материалами проекта, освещением и коллизиями опор.
   Компонент `LocationArrival` загружает префаб по имени сцены.
3. Проверить `python scripts/validate_assets.py` и прогон `AdventureReview.Run`.
