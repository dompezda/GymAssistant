import { useState } from "react";

type WorkoutSessionSetParams = {
    id: string;
    setNumber: number;
    weight: number | null;
    reps: number | null;
    onWeightChanged: (value: number | null) => void;
    onRepsChanged: (value: number | null) => void;
    isSaving: boolean;
    canDelete:boolean;
    onDelete: (value: string) => void;
};

export default function WorkoutSessionSetRow(params: WorkoutSessionSetParams) {
    const [weight, setWeight] = useState<string>(
        params.weight?.toString() ?? ""
    );

    const [reps, setReps] = useState<string>(
        params.reps?.toString() ?? ""
    );

    const setNumber = params.setNumber;

    return (
        <div className="set-row" key={params.id}>
            <div className="set-field set-number">
                {setNumber}
            </div>

            <div className="set-field">
                <input
                    aria-label={`Ciężar serii ${setNumber}`}
                    value={weight}
                    placeholder="kg"
                    inputMode="decimal"
                    disabled={params.isSaving}
                    onChange={(e) => setWeight(e.target.value)}
                    onBlur={(e) => {
                        const normalized = e.target.value.trim().replace(",", ".");
                        const value = normalized === "" ? null : Number(normalized);

                        if (value !== null && (!Number.isFinite(value) || value < 0)) {
                            setWeight(params.weight?.toString() ?? "");
                            return;
                        }

                        if (value !== params.weight) {
                            params.onWeightChanged(value);
                        }
                    }}
                />
            </div>

            <div className="set-field">
                <input
                    aria-label={`Powtórzenia serii ${setNumber}`}
                    value={reps}
                    placeholder="reps"
                    inputMode="numeric"
                    disabled={params.isSaving}
                    onChange={(e) => setReps(e.target.value)}
                    onBlur={(e) => {
                        const normalized = e.target.value.trim();
                        const value = normalized === "" ? null : Number(normalized);

                        if (value !== null && (
                            !Number.isFinite(value) ||
                            !Number.isInteger(value) ||
                            value < 0
                        )) {
                            setReps(params.reps?.toString() ?? "");
                            return;
                        }

                        if (value !== params.reps) {
                            params.onRepsChanged(value);
                        }
                    }}
                />
            </div>
            <button
              type="button"
              className="btn-delete-set"
              aria-label={`Usuń serię ${params.setNumber}`}
              disabled= {!params.canDelete}
              onClick={() =>params.onDelete(params.id)}>
              🗑️
            </button>
        </div>
    );
}