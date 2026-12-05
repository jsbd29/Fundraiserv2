import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { Navbar } from './Navbar';

// The FundFriends page frame from Figma, shared by every page:
//
//   green page (body, bg-page)
//   ┌─ sheet: off-white, rounded 18px ─────────────┐
//   │ logo  [ search .......... 🔍 ]   links       │  ← Navbar
//   │▓▓▓▓▓▓▓▓▓▓▓▓▓ pink rule ▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓│
//   │ page content (children)                      │
//   └──────────────────────────────────────────────┘
//   About  Contact                                    ← footer, on the green
//
// Figma's sheet is 1306px wide on a 1440px frame. max-w-[1306px] keeps that size on big
// screens, and the side gap shrinks on smaller ones so phones don't waste space.
export function Layout({ children }: { children: ReactNode }) {
    return (
        <div className="min-h-screen px-2 pt-3 sm:px-6 sm:pt-6 lg:px-16 lg:pt-10">
            <div className="mx-auto max-w-[1306px] overflow-visible rounded-sheet bg-sheet shadow-glass-sm">
                <Navbar />
                {/* Decorative, so hidden from screen readers. 13px tall, as in Figma. */}
                <div aria-hidden className="h-2 bg-rule sm:h-[13px]" />
                <main className="min-h-[60vh] px-4 pt-6 pb-12 sm:px-8 lg:px-12">{children}</main>
            </div>

            <footer className="mx-auto flex max-w-[1306px] gap-6 px-4 py-4 text-sm text-ink sm:px-12">
                <Link to="/about" className="hover:underline">
                    About
                </Link>
                <Link to="/contact" className="hover:underline">
                    Contact
                </Link>
            </footer>
        </div>
    );
}
