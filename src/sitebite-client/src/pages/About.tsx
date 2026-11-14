
function About() {
    return (
        <div className="about-page">
            <section className="panel about-intro">
                <span className="about-label">[ ABOUT THE PROJECT ]</span>
                <h2>What is SITEBITE?</h2>

                <p>
                    SITEBITE is a simple URL shortening service designed
                    to transform long and complicated web addresses into
                    short, easy-to-share links.
                </p>

                <p>
                    Create, manage and organize your shortened URLs
                    through a clean and straightforward interface.
                </p>
            </section>

            <section className="panel about-section">
                <h2>How it works</h2>

                <div className="about-steps">
                    <div className="about-step">
                        <span>01</span>
                        <h3>Paste your URL</h3>
                        <p>Enter the original web address you want to shorten.</p>
                    </div>

                    <div className="about-step">
                        <span>02</span>
                        <h3>Get a short link</h3>
                        <p>SITEBITE generates a unique short code for your URL.</p>
                    </div>

                    <div className="about-step">
                        <span>03</span>
                        <h3>Share it</h3>
                        <p>Copy your new link and share it anywhere.</p>
                    </div>
                </div>
            </section>

            <section className="panel about-section">
                <h2>Features</h2>

                <ul className="about-features">
                    <li>Create short URLs in seconds</li>
                    <li>Manage your personal list of links</li>
                    <li>Edit and delete existing links</li>
                    <li>Search and sort your links</li>
                    <li>Light and dark themes</li>
                    <li>Anonymous sessions — no registration required</li>
                </ul>
            </section>

            <section className="panel about-section">
                <h2>Privacy</h2>

                <p>
                    SITEBITE uses anonymous browser sessions to associate
                    created links with their owner. No account registration
                    is required.
                </p>

                <p>
                    Your session is maintained using a secure,
                    HttpOnly browser cookie.
                </p>
            </section>
        </div>
    );
}

export default About;
