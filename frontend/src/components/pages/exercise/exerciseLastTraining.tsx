import { useEffect, useState } from "react";
import { fetchApi } from "../../../api/fetchApi";
import { formatWorkoutDate } from "../../../utils/dateUtils";
import "./exerciseLastTraining.css";

export type LastTraining = {
    startedAt: string;
    sets: WorkoutSessionSet[];
};

type LastTrainingResponse = {
    startedAt: string | null;
    sets: WorkoutSessionSet[];
};
type WorkoutSessionSet = {
    id: string; // WorkoutSessionSetId
    setNumber: number;
    weight: number | null;
    reps: number | null;
};

type LastTrainingProps = {
    exerciseId: string;
    lastTraining: LastTraining | undefined | null;
    onFetched: (exerciseId: string, data: LastTraining | null) => void;
};

export default function ExerciseLastTraining({
    exerciseId,
    lastTraining,
    onFetched,
}: LastTrainingProps) {
    const [errorMessage, setErrorMessage] = useState<string>("");
    const [showData, setShowData] = useState<boolean>(false);
    useEffect(() => {
        if (!exerciseId) return;
        if (lastTraining !== undefined) return;
        let ignore = false;
        async function getMyTraining() {
            setErrorMessage("");
            try {
                const res = await fetchApi(
                    `/api/exercises/${exerciseId}/lastTraining`,
                    {
                        method: "GET",
                        headers: {
                            "Content-Type": "application/json",
                        },
                    },
                );
                if (ignore) return;
                if (!res.ok) {
                    setErrorMessage(
                        `Błąd przy odczycie sesji z serwera.`,
                    );
                    return;
                }
                const data: LastTrainingResponse = await res.json();
                if (ignore) return;
                if (data.startedAt === null) {
                    onFetched(exerciseId, null);
                    return;
                }
                const lt: LastTraining = {
                    startedAt: data.startedAt,
                    sets: data.sets,
                };
                onFetched(exerciseId, lt);
                return;
            } catch (error) {
                if (ignore) return;
                setErrorMessage("Nie udało się pobrać historii");
                console.log(`Błąd przy pobieraniu historii ćwiczenia ${error}`);
                return;
            }
        }
        getMyTraining();
        return () => {
            ignore = true;
        };
    }, [exerciseId, lastTraining, onFetched]);

    return (
        <section className="exercise-last-training-page">
            {
                <div className="header">
                    <div>
                        <div>Ostatni trening</div>
                        {lastTraining && (
                            <div>
                                {formatWorkoutDate(lastTraining.startedAt)}
                            </div>
                        )}
                    </div>
                    <button
                        type="button"
                        aria-expanded={showData}
                        className="btn btn-secondary last-training-button"
                        onClick={() => setShowData((prev) => !prev)}
                    >
                        {showData ? "Schowaj" : "Pokaż historię"}
                    </button>
                </div>
            }
            {showData && (
                <div>
                    {lastTraining === undefined && (
                        <div>
                            {errorMessage === ""
                                ? "Ładowanie..."
                                : errorMessage}
                        </div>
                    )}
                    {lastTraining === null && (
                        <div>Brak historii ćwiczenia</div>
                    )}
                    {lastTraining && (
                        <div>
                            <div>
                                <div className="header-row">
                                    <div className="elem">Seria</div>
                                    <div className="elem">Ciężar</div>
                                    <div className="elem">Powtórzenia</div>
                                </div>
                                {lastTraining.sets.map((e) => (
                                    <div className="row" key={e.id}>
                                        <div className="elem">
                                            {e.setNumber}
                                        </div>
                                        <div className="elem">
                                            {e.weight === null
                                                ? "—"
                                                : `${e.weight} kg`}
                                        </div>
                                        <div className="elem">
                                            {e.reps ?? "—"}
                                        </div>
                                    </div>
                                ))}
                            </div>
                        </div>
                    )}
                </div>
            )}
        </section>
    );
}
