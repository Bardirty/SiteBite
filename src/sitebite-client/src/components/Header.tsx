
import { NavLink } from 'react-router-dom';
import ThemeSwitcher from './ThemeSwitcher';

function Header() {
    return (
        <header className="site-header">
            <ThemeSwitcher />

            <h1>SITE_BITE</h1>
            <p>Simple URL shortening service</p>

            <nav className="site-navigation">
                <NavLink
                    to="/"
                    end
                    className={({ isActive }) => isActive ? 'active' : ''}
                >
                    [ Home ]
                </NavLink>

                <NavLink to="/links">
                    [ My Links ]
                </NavLink>

                <NavLink to="/about">
                    [ About ]
                </NavLink>
            </nav>
        </header>
    );
}

export default Header;
