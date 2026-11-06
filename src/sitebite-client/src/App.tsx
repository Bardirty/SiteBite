import { useCallback, useEffect, useState } from 'react';
import { linksApi } from './api/linksApi';
import CreateLinkForm from './components/CreateLinkForm';
import type { ShortLink } from './types/link';
import ThemeSwitcher from './components/ThemeSwitcher';
import './App.css';

function formatDate(date: string) {
    return new Date(date).toLocaleString('pl-PL', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        hour12: false,
    });
}

function App() {
    const [links, setLinks] = useState<ShortLink[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const [linkToDelete, setLinkToDelete] = useState<string | null>(null);
    const [notification, setNotification] = useState<string | null>(null);
    const [errorMessage, setErrorMessage] = useState<string | null>(null);
    const [isNotificationClosing, setIsNotificationClosing] = useState(false);

    const loadLinks = useCallback(async () => {
        setLoading(true);
        
        try {
            const data = await linksApi.getAll();

            setLinks(data);
            setError(null);
        } catch (err) {
            setError(
                err instanceof Error
                    ? err.message
                    : 'Failed to load links.'
            );
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        loadLinks();
    }, [loadLinks]);
    
    useEffect(() => {
        if (!notification) return;

        setIsNotificationClosing(false);

        const closeTimeout = window.setTimeout(() => {
            setIsNotificationClosing(true);
        }, 2200);

        const removeTimeout = window.setTimeout(() => {
            setNotification(null);
        }, 2500);

        return () => {
            window.clearTimeout(closeTimeout);
            window.clearTimeout(removeTimeout);
        };
    }, [notification]);
    

    const handleLinkCreated = (link: ShortLink) => {
        setLinks(previousLinks => [link, ...previousLinks]);
    };

    const handleCopy = async (url: string) => {
        try {
            await navigator.clipboard.writeText(url);
            setNotification('LINK COPIED SUCCESSFULLY!');
        } catch {
            setNotification('FAILED TO COPY LINK!');
        }
    };

    const handleDelete = (id: string) => {
        setLinkToDelete(id);
    };

    const confirmDelete = async () => {
        if (!linkToDelete) return;

        try {
            await linksApi.delete(linkToDelete);

            setLinks(previousLinks =>
                previousLinks.filter(link => link.id !== linkToDelete)
            );

            setLinkToDelete(null);
        } catch (err) {
            setLinkToDelete(null);

            setErrorMessage(
                err instanceof Error
                    ? err.message
                    : 'Failed to delete link.'
            );
        }
    };

    return (
        <div className="site-container">
            <header className="site-header">
                <ThemeSwitcher />
                
                <h1>SITEBITE</h1>
                <p>Simple URL shortening service</p>
                <nav>
                    <a href="/">[ Home ]</a>
                    {' '}
                    <a href="#links">[ My Links ]</a>
                    {' '}
                    <a href="#about">[ About ]</a>
                </nav>
            </header>

            <main>
                <section className="panel">
                    <h2>Shorten your URL</h2>
                    <CreateLinkForm onLinkCreated={handleLinkCreated} />
                </section>

                <section className="panel" id="links">
                    <h2>My Links</h2>

                    {loading && !error && (
                        <div className="loading-state">
                            <div className="loading-spinner" />
                            <span>FETCHING URL RECORDS...</span>
                        </div>
                    )}
                    
                    {error && (
                        <div className="error-state">
                            <div className="error-icon">[ ! ]</div>

                            <h3>[ CONNECTION FAILED ]</h3>

                            <p>{error}</p>

                            <span>Unable to retrieve URL records.</span>

                            <button
                                onClick={loadLinks}
                                disabled={loading}
                            >
                                {loading ? 'RECONNECTING...' : 'RETRY CONNECTION'}
                            </button>
                        </div>
                    )}

                    {!loading && !error && links.length === 0 && (
                        <div className="empty-state">
                            <div className="empty-icon">[ ! ]</div>

                            <h3>[ NO RECORDS FOUND ]</h3>

                            <p>
                                There are currently no shortened URLs
                                in your collection.
                            </p>

                            <span>Create your first link above!</span>

                            <small>ERROR CODE: 404 / EMPTY COLLECTION</small>
                        </div>
                    )}

                    {links.map((link, index) => {
                        const isExpired = link.expiresAt
                            ? new Date(link.expiresAt) <= new Date()
                            : false;

                        return (
                            <div
                                className="link-entry"
                                key={link.id}
                                style={{
                                    animationDelay: `${Math.min(index * 60, 360)}ms`
                                }}
                            >
                                <div className="link-header">
                                    <h3>
                                        [ LINK #{String(index + 1).padStart(3, '0')} ]
                                    </h3>

                                    <span className={isExpired ? 'status-expired' : 'status-active'}>
                                        {isExpired ? 'EXPIRED' : 'ACTIVE'}
                                    </span>
                                </div>

                                <p className="link-original">
                                    Original: {link.originalUrl}
                                </p>

                                <div className="link-actions">
                                    <a href={link.shortUrl} target="_blank" rel="noreferrer">
                                        {link.shortUrl}
                                    </a>

                                    <button onClick={() => handleCopy(link.shortUrl)}>
                                        Copy
                                    </button>

                                    <button
                                        className="delete-button"
                                        onClick={() => handleDelete(link.id)}
                                    >
                                        DELETE
                                    </button>
                                </div>

                                <p className="link-date">
                                    Created: {formatDate(link.createdAt)}
                                </p>
                            </div>
                        );
                    })}
                </section>
            </main>

            <footer id="about">
                SITEBITE © 2026, Danil Bardakov
            </footer>

            {linkToDelete && (
                <div className="modal-overlay">
                    <div className="modal-window">
                        <div className="modal-header">
                            <span>SITEBITE — SYSTEM MESSAGE</span>
                            <button
                                className="modal-close"
                                onClick={() => setLinkToDelete(null)}
                            >
                                X
                            </button>
                        </div>

                        <div className="modal-content">
                            <h2>Delete this link?</h2>

                            <p>
                                Are you sure you want to permanently delete this URL?
                            </p>

                            <div className="modal-actions">
                                <button onClick={() => setLinkToDelete(null)}>
                                    CANCEL
                                </button>

                                <button
                                    className="modal-delete"
                                    onClick={confirmDelete}
                                >
                                    DELETE
                                </button>
                            </div>
                        </div>
                    </div>
                </div>
            )}
            {notification && (
                <div className={`notification ${isNotificationClosing ? 'notification-closing' : ''}`}>
                    <span>{notification}</span>

                    <button onClick={() => setNotification(null)}>
                        X
                    </button>
                </div>
            )}
            {errorMessage && (
                <div className="modal-overlay">
                    <div className="modal-window">
                        <div className="modal-header error-header">
                            <span>SITEBITE — SYSTEM ERROR</span>

                            <button
                                className="modal-close"
                                onClick={() => setErrorMessage(null)}
                            >
                                X
                            </button>
                        </div>

                        <div className="modal-content">
                            <h2>Operation failed!</h2>

                            <p>{errorMessage}</p>

                            <div className="modal-actions">
                                <button onClick={() => setErrorMessage(null)}>
                                    OK
                                </button>
                            </div>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}

export default App;