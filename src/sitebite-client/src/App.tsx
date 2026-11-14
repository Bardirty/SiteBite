
import { useEffect, useState } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';

import Layout from './components/Layout';
import Home from './pages/Home';
import MyLinks from './pages/MyLinks';
import About from './pages/About';

import { sessionApi } from './api/sessionApi';

import './App.css'

function App() {
    const [initialized, setInitialized] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const initializeSession = async () => {
        setInitialized(false);
        setError(null);

        try {
            await sessionApi.initialize();
            setInitialized(true);
        } catch {
            setError('Unable to connect to the server. Please try again.');
        }
    };

    useEffect(() => {
        initializeSession();
    }, []);

    if (error) {
        return (
            <div className="session-message">
                <p>{error}</p>
                <button onClick={initializeSession}>
                    RETRY
                </button>
            </div>
        );
    }

    if (!initialized) {
        return (
            <div className="session-message">
                <p>Initializing session...</p>
            </div>
        );
    }

    return (
        <Routes>
            <Route element={<Layout />}>
                <Route path="/" element={<Home />} />
                <Route path="/links" element={<MyLinks />} />
                <Route path="/about" element={<About />} />
                <Route path="*" element={<Navigate to="/" replace />} />
            </Route>
        </Routes>
    );
}

export default App;
