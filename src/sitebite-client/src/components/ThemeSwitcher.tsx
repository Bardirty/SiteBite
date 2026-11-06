
import { useTheme } from '../contexts/ThemeContext';

function ThemeSwitcher() {
    const { theme, setTheme } = useTheme();

    return (
        <div className="theme-switcher">
            <button
                className={theme === 'day' ? 'theme-active' : ''}
                onClick={() => setTheme('day')}
            >
                ☀ DAY
            </button>

            <button
                className={theme === 'night' ? 'theme-active' : ''}
                onClick={() => setTheme('night')}
            >
                ☾ NIGHT
            </button>

            <button
                className={theme === 'auto' ? 'theme-active' : ''}
                onClick={() => setTheme('auto')}
            >
                AUTO
            </button>
        </div>
    );
}

export default ThemeSwitcher;
