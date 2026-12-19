export function formatWorkoutDate(date: string) {
  const workoutDate = new Date(date);
  return workoutDate.toLocaleDateString("pl-PL", {
    day: "numeric",
    month: "long",
    year: "numeric",
  });
}