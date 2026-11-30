import { useEffect, useState } from 'react';
import api from '../api/client';

export default function MyBookings() {
    const [bookings, setBookings] = useState([]);
    const [waitlist, setWaitlist] = useState([]);
    const [notifications, setNotifications] = useState([]);
    const [message, setMessage] = useState('');

    const loadData = async () => {
        try {
            const [bRes, wRes, nRes] = await Promise.all([
                api.get('/bookings/my'),
                api.get('/bookings/my-waitlist'),
                api.get('/notifications'),
            ]);
            setBookings(bRes.data);
            setWaitlist(wRes.data);
            setNotifications(nRes.data);
        } catch {
            setMessage('Failed to load your booking data.');
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const handleCancel = async (bookingId) => {
        try {
            await api.patch(`/bookings/${bookingId}/cancel`);
            setMessage('Booking cancelled. Next waitlisted participant (if any) has been promoted.');
            loadData();
        } catch (err) {
            setMessage(err.response?.data?.message || 'Could not cancel booking.');
        }
    };

    const handleMarkRead = async (id) => {
        await api.patch(`/notifications/${id}/read`);
        loadData();
    };

    return (
        <div className="max-w-6xl mx-auto p-6 space-y-8">
            <h1 className="text-2xl font-bold text-slate-800">My Bookings & Notifications</h1>

            {message && (
                <div className="p-3 rounded-lg bg-indigo-50 text-indigo-800 border border-indigo-200 text-sm">
                    {message}
                </div>
            )}

            {/* Bookings */}
            <section className="bg-white rounded-xl border border-slate-200 p-5">
                <h2 className="text-lg font-semibold text-slate-800 mb-4">Booking History</h2>
                {bookings.length === 0 ? (
                    <p className="text-sm text-slate-500">You have not booked any events yet.</p>
                ) : (
                    <div className="overflow-x-auto">
                        <table className="w-full text-sm text-left">
                            <thead className="bg-slate-50 text-slate-600 border-b">
                            <tr>
                                <th className="py-2.5 px-3">Event</th>
                                <th className="py-2.5 px-3">Location</th>
                                <th className="py-2.5 px-3">Date</th>
                                <th className="py-2.5 px-3">Status</th>
                                <th className="py-2.5 px-3 text-right">Action</th>
                            </tr>
                            </thead>
                            <tbody className="divide-y">
                            {bookings.map((b) => (
                                <tr key={b.id}>
                                    <td className="py-2.5 px-3 font-medium text-slate-800">{b.eventTitle}</td>
                                    <td className="py-2.5 px-3 text-slate-600">{b.eventLocation}</td>
                                    <td className="py-2.5 px-3 text-slate-600">
                                        {new Date(b.eventStartDateTime).toLocaleString()}
                                    </td>
                                    <td className="py-2.5 px-3">
                      <span
                          className={`px-2 py-0.5 rounded-full text-xs font-medium ${
                              b.status === 'Confirmed'
                                  ? 'bg-emerald-50 text-emerald-700'
                                  : b.status === 'Attended'
                                      ? 'bg-indigo-50 text-indigo-700'
                                      : 'bg-slate-100 text-slate-600'
                          }`}
                      >
                        {b.status}
                      </span>
                                    </td>
                                    <td className="py-2.5 px-3 text-right">
                                        {b.status === 'Confirmed' && (
                                            <button
                                                onClick={() => handleCancel(b.id)}
                                                className="text-red-600 hover:underline text-xs font-medium cursor-pointer"
                                            >
                                                Cancel
                                            </button>
                                        )}
                                    </td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>

            {/* Waitlist */}
            <section className="bg-white rounded-xl border border-slate-200 p-5">
                <h2 className="text-lg font-semibold text-slate-800 mb-4">Active Waitlist</h2>
                {waitlist.length === 0 ? (
                    <p className="text-sm text-slate-500">You are not on any waitlist.</p>
                ) : (
                    <ul className="divide-y text-sm">
                        {waitlist.map((w) => (
                            <li key={w.id} className="py-2.5 flex justify-between items-center">
                                <span className="font-medium text-slate-800">{w.eventTitle}</span>
                                <span className="text-amber-700 bg-amber-50 px-2.5 py-0.5 rounded-full text-xs font-medium">
                  Position #{w.position}
                </span>
                            </li>
                        ))}
                    </ul>
                )}
            </section>

            {/* Notifications */}
            <section className="bg-white rounded-xl border border-slate-200 p-5">
                <h2 className="text-lg font-semibold text-slate-800 mb-4">Notifications</h2>
                {notifications.length === 0 ? (
                    <p className="text-sm text-slate-500">No notifications yet.</p>
                ) : (
                    <ul className="divide-y text-sm">
                        {notifications.map((n) => (
                            <li
                                key={n.id}
                                className={`py-3 flex justify-between items-center gap-4 ${
                                    n.isRead ? 'text-slate-500' : 'text-slate-900 font-medium'
                                }`}
                            >
                                <div>
                                    <p>{n.message}</p>
                                    <span className="text-xs text-slate-400">
                    {new Date(n.createdAt).toLocaleString()} • {n.type}
                  </span>
                                </div>
                                {!n.isRead && (
                                    <button
                                        onClick={() => handleMarkRead(n.id)}
                                        className="text-xs text-indigo-600 hover:underline shrink-0 cursor-pointer"
                                    >
                                        Mark read
                                    </button>
                                )}
                            </li>
                        ))}
                    </ul>
                )}
            </section>
        </div>
    );
}