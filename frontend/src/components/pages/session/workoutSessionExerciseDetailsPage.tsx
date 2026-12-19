import type { LastTraining } from "../exercise/exerciseLastTraining";
import ExerciseLastTraining from "../exercise/exerciseLastTraining";
import WorkoutSessionSetRow from "./workoutSessionSetRow";

    type WorkoutSession = {
    id: string;
    workoutTemplateId: string | null;
    exercises: WorkoutSessionExercise[];
    };
    type WorkoutSessionExercise = {
    id: string; // WorkoutSessionExerciseId - TO idzie do dirtyIds
    exerciseId: string; // ExerciseId ze słownika
    exerciseName: string;
    order: number;
    sets: WorkoutSessionSet[];
    };

    type WorkoutSessionSet = {
    id: string; // WorkoutSessionSetId
    setNumber: number;
    weight: number | null;
    reps: number | null;
    };

    type WorkoutSessionExerciseParams = {
        //onClose: () => void;
        isOpen:boolean;
        exercise: WorkoutSessionExercise | null;
        isSaving: boolean
        setSession: React.Dispatch<
        React.SetStateAction<WorkoutSession | null>>
        onExerciseChanged: (exerciseId: string) => void
        lastTraining: LastTraining | undefined | null;
        onLastTrainingFetched: (exerciseId: string, data: LastTraining | null) => void;
    }

    export default function WorkoutSessionExerciseDetails({
        isOpen,
        exercise,
        isSaving,
        setSession,
        onExerciseChanged,
        lastTraining,
        onLastTrainingFetched
    }: WorkoutSessionExerciseParams) {
       
  if (!isOpen || !exercise)
    return null;
  function addSet(): void {
    if (isSaving || !exercise) return;
    onExerciseChanged(exercise.id);
    const guid = crypto.randomUUID();
    setSession((prev)=> 
    {
      if(!prev)
        return prev;

    return {
    ...prev,
    exercises: prev.exercises.map((item:WorkoutSessionExercise) =>
    {
      if (item.id !== exercise.id)
        return item;

        const newSet : WorkoutSessionSet ={
          id: guid,
          setNumber: item.sets.length+1,
          weight: null,  
          reps : null,           
        }
        //markExerciseDirty(exercise.id);
      return {
        ...item,
        sets:
        [
          ...item.sets,
          newSet
        ]
      }
    })}
    
  })
  }

  function deleteSet(setId: string): void {
    if (isSaving || !exercise) return;
    if (exercise.sets.length <= 1) return;
    if (!exercise.sets.some(set => set.id === setId)) return;
    onExerciseChanged(exercise.id);
    setSession((prev)=>{
      if(!prev)
        return prev;
      return{
        ...prev,
        exercises: prev.exercises.map((item:WorkoutSessionExercise)=>
        {
          if(item.id !== exercise.id)
            return item;

          if(item.sets.length<=1)
            return item
          return {
            ...item,
            sets: item.sets.filter((set)=> set.id !==setId)
            .map((newSet,index)=> (
            {
              ...newSet,
              setNumber: index+1
            }))
          }
        })
      }
    })
  }
  
  function updateSetValue(
  setId: string,
  field: "weight" | "reps",
  value: number | null
) {
  if (isSaving || !exercise) return;
onExerciseChanged(exercise.id);
    setSession(prev => {
    if (!prev) return prev;
    
    return {
      ...prev,
      exercises: prev.exercises.map((item:WorkoutSessionExercise) => {
        if (item.id !== exercise.id) {
          return item;
        }
        return {
          ...item,
          sets: item.sets.map(set => {
            if (set.id !== setId) {
              return set;
            }
            return {
              ...set,
              [field]: value
            };
          })
        };
      })
    };
  });
  }
       
return (
  <div className="workout-session-details">
    <h2 className="exercise-title">{exercise.exerciseName}</h2>

    <article className="exercise-card">
      <ExerciseLastTraining
          exerciseId={exercise.exerciseId}
          lastTraining={lastTraining}
          onFetched={onLastTrainingFetched}
      />
      <div className="sets-list">
        <div className="set-row sets-header">
          <span>Seria</span>
          <span>Ciężar</span>
          <span>Powtórzenia</span>
          <span />
        </div>
        {exercise.sets.map((set) => (
          <WorkoutSessionSetRow
              key={set.id}
              id={set.id}
              reps={set.reps}
              setNumber={set.setNumber}
              weight={set.weight}
              onRepsChanged={(value) => updateSetValue(set.id, "reps", value)}
              onWeightChanged={(value) => updateSetValue(set.id, "weight", value)}
              isSaving={isSaving}
              canDelete={exercise.sets.length > 1 && !isSaving}
              onDelete={deleteSet}
          />
      ))}
      </div>
      <button
        type="button"
        className="btn btn-primary add-set-button"
        disabled={isSaving}
        onClick={addSet}
      >
        + Dodaj serię
      </button>
    </article>
  </div>
);
 }