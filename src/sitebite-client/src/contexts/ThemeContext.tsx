import {
    createContext,
    useContext,
    useState,
    useEffect,
    type ReactNode,
} from 'react';

export type ThemeMode = 'day' | 'night' | 'auto';

interface ThemeContextType {
    theme: ThemeMode;
    setTheme: (theme: ThemeMode) => void;
}

const ThemeContext = createContext<ThemeContextType | undefined>(undefined);

export function ThemeProvider({ children }: { children: ReactNode }) {
    const [theme, setTheme] = useState<ThemeMode>(() => {
        const saved = localStorage.getItem('sitebite-theme');

        if (saved === 'day' || saved === 'night' || saved === 'auto') {
            return saved;
        }

        return 'auto';
    });
    
    useEffect(() => {
        localStorage.setItem('sitebite-theme', theme);
    }, [theme]);

    useEffect(() => {
        const applyTheme = () => {
            const effectiveTheme = getEffectiveTheme(theme);

            document.documentElement.dataset.theme = effectiveTheme;
        };

        applyTheme();

        const intervalId = window.setInterval(applyTheme, 60_000);

        return () => window.clearInterval(intervalId);
    }, [theme]);
    
    return (
        <ThemeContext.Provider value={{ theme, setTheme }}>
            {children}
        </ThemeContext.Provider>
    );
}

function getEffectiveTheme(theme: ThemeMode): 'day' | 'night' {
    if (theme === 'day' || theme === 'night') {
        return theme;
    }

    const currentHour = new Date().getHours();

    return currentHour >= 7 && currentHour < 20
        ? 'day'
        : 'night';
}

export function useTheme() {
    const context = useContext(ThemeContext);

    if (!context) {
        throw new Error('useTheme must be used within ThemeProvider');
    }

    return context;
}