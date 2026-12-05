import { Link } from 'react-router-dom';

// A placeholder for pages that are in the Figma design but not built yet (About, Contact,
// and later Subscriptions / Payment methods). Better than a broken link or a silent
// redirect: the user sees where they are and how to go back.
export function ComingSoonPage({ title }: { title: string }) {
    return (
        <div className="mx-auto max-w-md py-12 text-center">
            <h1 className="h-page">{title}</h1>
            <p className="mt-3 text-ink-muted">This page is coming soon.</p>
            <Link to="/" className="btn btn-primary mt-6">
                Back to Home
            </Link>
        </div>
    );
}
