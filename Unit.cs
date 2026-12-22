using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class Unit
    {
        public int X { get; set; }
        public int Y { get; set; }

        public IUnitRole CurrentRole { get; private set; }
        public int Payload { get; set; }
        public char PayloadType { get; set; }

        private int _currentTargetX = -1;
        private int _currentTargetY = -1;

        public int MaxCapacity { get; set; } = GameConfig.BaseMaxCapacity;
        public int WorkTimer { get; set; } = 0;
        private Action<World> _pendingWork = null;
        public int PathingAttempts { get; set; } = 0;
        public int TargetX { get; set; } = -1;
        public int TargetY { get; set; } = -1;
        public Action<int, int> OnSettle { get; set; }
        public int StuckCounter { get; set; } = 0;

        public Unit(int startX, int startY)
        {
            X = startX;
            Y = startY;
            CurrentRole = Roles.Idle;
        }

        public void SetRole(IUnitRole newRole)
        {
            CurrentRole = newRole;
        }

        public void ClearPayload()
        {
            Payload = 0;
            PayloadType = '\0';
        }

        public void UpdateAction(World world, Settlement settlement)
        {
            // 1. ПЕРЕВІРКА ТАЙМЕРА (Логіка, яка була втрачена)
            // Якщо юніт працює, він не шукає нових цілей, а просто чекає
            if (WorkTimer > 0)
            {
                WorkTimer--;
                if (WorkTimer <= 0 && _pendingWork != null)
                {
                    _pendingWork(world); // Виконуємо відкладену роботу (напр. зрубати дерево)
                    _pendingWork = null;
                }
                return; // Перериваємо метод, поки не закінчимо роботу
            }

            // 2. Якщо вільні - виконуємо логіку ролі
            CurrentRole?.Execute(this, world, settlement);
        }

        public bool FindTarget(World world, Settlement settlement, Dictionary<TileType, int> targets, Action<World, int, int, Settlement> onTargetReached, int searchRadius = GameConfig.UnitSearchRadius)
        {
            int targetX = -1;
            int targetY = -1;
            int minDistance = int.MaxValue; // Замість магічного 9999

            // 1. ПОШУК НАЙБЛИЖЧОЇ ЦІЛІ
            for (int y = Math.Max(0, Y - searchRadius); y < Math.Min(GameConfig.MapHeight, Y + searchRadius); y++)
            {
                for (int x = Math.Max(0, X - searchRadius); x < Math.Min(GameConfig.MapWidth, X + searchRadius); x++)
                {
                    TileType currentType = world.Map[x, y].Type;

                    if (targets.ContainsKey(currentType))
                    {
                        if (settlement.IsBlacklisted(x, y))
                        {
                            continue;
                        }

                        if (settlement.GetReservationCount(x, y) >= targets[currentType])
                        {
                            if (x != _currentTargetX || y != _currentTargetY)
                            {
                                continue;
                            }
                        }

                        int dist = Math.Abs(X - x) + Math.Abs(Y - y);
                        if (dist < minDistance)
                        {
                            minDistance = dist;
                            targetX = x;
                            targetY = y;
                        }
                    }
                }
            }

            // 2. ЯКЩО ЦІЛЬ ЗНАЙДЕНО
            if (targetX != -1)
            {
                // Оновлюємо броню, якщо ціль змінилася
                if (_currentTargetX != targetX || _currentTargetY != targetY)
                {
                    if (_currentTargetX != -1)
                    {
                        settlement.RemoveReservation(_currentTargetX, _currentTargetY);
                    }

                    settlement.AddReservation(targetX, targetY);
                    _currentTargetX = targetX;
                    _currentTargetY = targetY;
                }

                // 3. ПРИЙНЯТТЯ РІШЕННЯ: Працювати чи Йти?
                if (minDistance <= 1)
                {
                    PathingAttempts = 0;
                    TileType currentTargetType = world.Map[targetX, targetY].Type;
                    WorkTimer = GetWorkDuration(currentTargetType);

                    // Відкладаємо роботу до кінця WorkTimer
                    _pendingWork = (w) =>
                    {
                        onTargetReached(w, targetX, targetY, settlement);
                        settlement.RemoveReservation(targetX, targetY);
                    };

                    _currentTargetX = -1;
                    _currentTargetY = -1;
                }
                else
                {

                    MoveTowards(world, settlement, targetX, targetY);
                }
                return true;
            }

            return false;
        }

        public bool MoveTowards(World world, Settlement settlement, int targetX, int targetY)
        {
            PathingAttempts++;

            // ==========================================
            // МЕХАНІКА ТЕЛЕПОРТАЦІЇ (Захист від застрягання)
            // ==========================================
            if (PathingAttempts > GameConfig.MaxPathingAttempts)
            {
                // Просто примусово переносимо юніта на координати цілі!
                X = targetX;
                Y = targetY;
                PathingAttempts = 0; // Скидаємо лічильник

                // Повертаємо true, бо він успішно "дійшов". Наступного тіку він одразу почне працювати!
                return true;
            }

            int dx = 0;
            if (targetX > X) dx = 1;
            else if (targetX < X) dx = -1;

            int dy = 0;
            if (targetY > Y) dy = 1;
            else if (targetY < Y) dy = -1;

            // Спроба зробити крок по діагоналі
            if (IsWalkable(world, X + dx, Y + dy))
            {
                X += dx;
                Y += dy;
            }
            // Спроба обійти по горизонталі
            else if (dx != 0 && IsWalkable(world, X + dx, Y))
            {
                X += dx;
            }
            // Спроба обійти по вертикалі
            else if (dy != 0 && IsWalkable(world, X, Y + dy))
            {
                Y += dy;
            }
            // Якщо всі шляхи заблоковані - юніт просто стоїть на місці.
            // Його PathingAttempts зростатиме, і дуже скоро він просто телепортується.

            return true;
        }


        public void MoveRandom(World world)
        {
            int[] dx = { 0, 0, -1, 1, -1, 1, -1, 1 };
            int[] dy = { -1, 1, 0, 0, -1, -1, 1, 1 };
            int direction = world.Rand.Next(0, 8);

            int nextX = X + dx[direction];
            int nextY = Y + dy[direction];

            // Використовуємо наш єдиний метод IsWalkable замість дублювання
            if (IsWalkable(world, nextX, nextY))
            {
                X = nextX;
                Y = nextY;
            }
        }

        public void ClearTarget(Settlement settlement)
        {
            if (_currentTargetX != -1 && _currentTargetY != -1)
            {
                settlement.RemoveReservation(_currentTargetX, _currentTargetY);
                _currentTargetX = -1;
                _currentTargetY = -1;
            }
        }

        public bool IsWalkable(World world, int x, int y)
        {
            if (!world.IsValidPosition(x, y))
            {
                return false;
            }

            TileType type = world.Map[x, y].Type;
            return type != TileType.Water && type != TileType.Mountain;
        }

        private int GetWorkDuration(TileType targetSymbol)
        {
            switch (targetSymbol)
            {
                case TileType.TreeBig: return GameConfig.WorkTimeTreeBig;
                case TileType.Building: return GameConfig.WorkTimeBuilding;
                case TileType.FarmEmpty: return GameConfig.WorkTimeFarmEmpty;
                case TileType.FarmReady: return GameConfig.WorkTimeFarmReady;
                case TileType.BerryBush: return GameConfig.WorkTimeBerryBush;
                case TileType.CityHall: return GameConfig.WorkTimeCityHall;
                default: return GameConfig.WorkTimeDefault;
            }
        }
    }
}

