namespace PracticalParallelization
{
  using System;
  using System.Collections.Concurrent;
  using System.Collections.Generic;
  using System.Diagnostics;
  using System.IO;
  using System.Linq;
  using System.Text;
  using System.Threading;
  using System.Threading.Tasks;
  using System.Threading.Tasks.Dataflow;
  using Easy.Common.Extensions;
  using Easy.Common;

  internal class Program
  {
    private const uint SanityCountToMatch = 4230497;
    private const uint TopCount = 100;

    private static readonly FileInfo InputFile = new FileInfo(@"plot.list");
    private static readonly char[] Separators = { ' ', '.', ',' };
    private static readonly HashSet<char> InvalidCharacters = new HashSet<char>(new[] { '®', '"', '\'', '!', '(', ')', '{', '}', '<', '>', '|', '?', '-', '_', '&' });
    private static readonly HashSet<string> StopWords = new HashSet<string>(new[] { "a", "about", "above", "above", "across", "after", "afterwards", "again", "against", "all", "almost", "alone", "along", "already", "also", "although", "always", "am", "among", "amongst", "amoungst", "amount", "an", "and", "another", "any", "anyhow", "anyone", "anything", "anyway", "anywhere", "are", "around", "as", "at", "back", "be", "became", "because", "become", "becomes", "becoming", "been", "before", "beforehand", "behind", "being", "below", "beside", "besides", "between", "beyond", "bill", "both", "bottom", "but", "by", "call", "can", "cannot", "cant", "co", "con", "could", "couldnt", "cry", "de", "describe", "detail", "do", "done", "down", "due", "during", "each", "eg", "eight", "either", "eleven", "else", "elsewhere", "empty", "enough", "etc", "even", "ever", "every", "everyone", "everything", "everywhere", "except", "few", "fifteen", "fify", "fill", "find", "fire", "first", "five", "for", "former", "formerly", "forty", "found", "four", "from", "front", "full", "further", "get", "give", "go", "had", "has", "hasnt", "have", "he", "hence", "her", "here", "hereafter", "hereby", "herein", "hereupon", "hers", "herself", "him", "himself", "his", "how", "however", "hundred", "ie", "if", "in", "inc", "indeed", "interest", "into", "is", "it", "its", "itself", "keep", "last", "latter", "latterly", "least", "less", "ltd", "made", "many", "may", "me", "meanwhile", "might", "mill", "mine", "more", "moreover", "most", "mostly", "move", "much", "must", "my", "myself", "name", "namely", "neither", "never", "nevertheless", "next", "nine", "no", "nobody", "none", "noone", "nor", "not", "nothing", "now", "nowhere", "of", "off", "often", "on", "once", "one", "only", "onto", "or", "other", "others", "otherwise", "our", "ours", "ourselves", "out", "over", "own", "part", "per", "perhaps", "please", "put", "rather", "re", "same", "see", "seem", "seemed", "seeming", "seems", "serious", "several", "she", "should", "show", "side", "since", "sincere", "six", "sixty", "so", "some", "somehow", "someone", "something", "sometime", "sometimes", "somewhere", "still", "such", "system", "take", "ten", "than", "that", "the", "their", "them", "themselves", "then", "thence", "there", "thereafter", "thereby", "therefore", "therein", "thereupon", "these", "they", "thickv", "thin", "third", "this", "those", "though", "three", "through", "throughout", "thru", "thus", "to", "together", "too", "top", "toward", "towards", "twelve", "twenty", "two", "un", "under", "until", "up", "upon", "us", "very", "via", "was", "we", "well", "were", "what", "whatever", "when", "whence", "whenever", "where", "whereafter", "whereas", "whereby", "wherein", "whereupon", "wherever", "whether", "which", "while", "whither", "who", "whoever", "whole", "whom", "whose", "why", "will", "with", "within", "without", "would", "yet", "you", "your", "yours", "yourself", "yourselves", "the", "pl:", "mv:", "by:", "Anonymous", "he's", "it's", "she's", "i'm" }, StringComparer.InvariantCultureIgnoreCase);

    /// <summary>
    /// Entry point of the demo. Checks that the input file <c>plot.list</c> (IMDb movie plot summaries)
    /// exists next to the executable, runs exactly one of the word-counting strategies below and measures it.
    /// </summary>
    /// <remarks>
    /// To compare the strategies, enable one <c>words = GetTopWords...()</c> line at a time and run the
    /// program again (preferably as a Release build). After the run, the ten most frequent words are printed,
    /// followed by the elapsed time, the number of garbage collections per generation (Gen-0/1/2) and the
    /// peak working set (maximum RAM used by the process). These figures let you compare not only speed but
    /// also memory pressure of each approach.
    /// Based on: https://www.nimaara.com/practical-parallelization-with-map-reduce-in-c/
    /// </remarks>
    private static void Main()
    {
      // https://www.nimaara.com/practical-parallelization-with-map-reduce-in-c/

      if (!File.Exists(InputFile.FullName))
      {
        Console.WriteLine($"File not found: {InputFile.FullName}\nSee: readme_plot.list.txt");
        Console.ReadLine();
        return;
      }

      Console.Write("Starting ");
      var stopWatch = Stopwatch.StartNew();
      IDictionary<string, uint> words;

       //           words = GetTopWordsSequential();
      //            words = GetTopWordsSequentialLINQ();
      //            words = GetTopWordsPLINQNaive();
      //            words = GetTopWordsPLINQ();
      words = GetTopWordsPLINQMapReduce();
      //            words = GetTopWordsPLINQConcurrentDictionary();
      //            words = GetTopWordsPLINQProducerConsumer();
      //            words = GetTopWordsParallelForEachMapReduce();
      //            words = GetTopWordsParallelForEachConcurrentDictionary();
      //            words = GetTopWordsProducerConsumer();
      //            words = GetTopWordsProducerConsumerEasier();
      //            words = GetTopWordsDataFlow();

      stopWatch.Stop();

      foreach (var word in words.Take(10))
      {
        Console.WriteLine($"{word.Key}\t{word.Value}");
      }

      //var sanityCount = (uint)words.Sum(pair => pair.Value);
      //if (SanityCountToMatch == sanityCount)
      //{
      using (var process = Process.GetCurrentProcess())
      {
        Console.WriteLine("Execution time: {0}\r\nGen-0: {1}, Gen-1: {2}, Gen-2: {3}\r\nPeak WrkSet: {4}",
            stopWatch.Elapsed.ToString(),
            GC.CollectionCount(0).ToString(),
            GC.CollectionCount(1).ToString(),
            GC.CollectionCount(2).ToString(),
            process.PeakWorkingSet64.ToString("n0"));
      }
      //}
      //else
      //{
      //    Console.WriteLine("Invalid results, expected a sanity count of: {0} but got: {1}",
      //        SanityCountToMatch.ToString("n0"), sanityCount.ToString("n0"));
      //}
      Console.ReadLine();
    }

    /// <summary>
    /// Reads a stream character by character and lazily returns each word as soon as it is complete
    /// (<c>yield return</c>). A word ends at one of the given separators or at a line break.
    /// </summary>
    /// <remarks>
    /// Because of the iterator (<c>yield return</c>), the whole file is never loaded into memory and no
    /// intermediate string array per line is created: only one <see cref="StringBuilder"/> is reused.
    /// This keeps allocations and garbage collections low, which is the point of this hand-written tokenizer.
    /// Note: the comparison <c>character == -1</c> never matches, because <c>(char)-1</c> becomes
    /// <c>'￿'</c>; and a word directly before the end of the file is not returned if the file does
    /// not end with a separator or line break.
    /// </remarks>
    /// <param name="input">The stream to read from (e.g. an opened file).</param>
    /// <param name="separators">Characters that separate words, in addition to CR and LF.</param>
    /// <param name="bufferSize">Size of the read buffer of the internal <see cref="StreamReader"/>.</param>
    /// <param name="leaveOpen"><c>true</c> to keep <paramref name="input"/> open after reading;
    /// <c>false</c> to close it together with the reader.</param>
    /// <returns>A lazily evaluated sequence of words.</returns>
    private static IEnumerable<string> GetWords(Stream input, char[] separators, int bufferSize = 4096, bool leaveOpen = true)
    {
      var set = new HashSet<char>(separators);
      using (var stream = new StreamReader(input, Encoding.UTF8, true, bufferSize, leaveOpen))
      {
        var builder = new StringBuilder();

        do
        {
          var character = (char)stream.Read();

          if (set.Contains(character) || character == '\r' || character == '\n' || character == -1)
          {
            if (builder.Length == 0) { continue; }

            var word = builder.ToString();
            builder.Clear();
            yield return word;
          }
          else
          {
            builder.Append(character);
          }
        } while (!stream.EndOfStream);
      }
    }

    /// <summary>
    /// Baseline: counts all words on a single thread with a classic <c>foreach</c> loop and a normal
    /// <see cref="Dictionary{TKey, TValue}"/>, then returns the <see cref="TopCount"/> most frequent words.
    /// </summary>
    /// <remarks>
    /// Uses the memory-friendly <see cref="GetWords"/> tokenizer. No locking is needed because only one
    /// thread writes to the dictionary. All parallel variants should be measured against this one: if a
    /// parallel version is not clearly faster, the extra complexity is not worth it.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsSequential()
    {
      Console.WriteLine(nameof(GetTopWordsSequential) + "...");

      var result = new Dictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);
      foreach (var word in GetWords(File.OpenRead(InputFile.FullName), Separators, 4096, false))
      {
        if (!IsValidWord(word)) { continue; }
        TrackWordsOccurrence(result, word);
      }

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Same task as <see cref="GetTopWordsSequential"/>, but written declaratively as a single LINQ query:
    /// read lines, split them into words, filter, group by word, count, sort and take the top entries.
    /// </summary>
    /// <remarks>
    /// Very readable, still single-threaded. <c>Split</c> creates a new string array for every line and
    /// <c>GroupBy</c> keeps every single occurrence in memory before counting, so this variant allocates
    /// considerably more than the hand-written loop (watch the Gen-0/1/2 and peak working set figures).
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsSequentialLINQ()
    {
      Console.WriteLine(nameof(GetTopWordsSequentialLINQ) + "...");

      return File.ReadLines(InputFile.FullName)
          .SelectMany(l => l.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
          .Where(IsValidWord)
          .GroupBy(x => x, StringComparer.InvariantCultureIgnoreCase)
          .Select(x => new { Word = x.Key, Count = (uint)x.Count() })
          .OrderByDescending(kv => kv.Count)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Word, kv => kv.Count);
    }

    /// <summary>
    /// First, naive attempt at parallelization: splitting and filtering run in parallel with
    /// <c>AsParallel()</c>, but the actual counting still happens in one ordinary <c>foreach</c> loop.
    /// </summary>
    /// <remarks>
    /// The <c>foreach</c> over a PLINQ query merges all results back onto the calling thread, so the
    /// expensive part (updating the dictionary) stays sequential. Writing to the non thread-safe
    /// <see cref="Dictionary{TKey, TValue}"/> is therefore safe here, but the speed-up is small and the
    /// merge adds overhead. Lesson: adding <c>AsParallel()</c> alone does not make a program fast.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsPLINQNaive()
    {
      Console.WriteLine(nameof(GetTopWordsPLINQNaive) + "...");

      var words = File.ReadLines(InputFile.FullName)
          .AsParallel()
          .SelectMany(l => l.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
          .Where(IsValidWord);

      var result = new Dictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);
      foreach (var word in words)
      {
        TrackWordsOccurrence(result, word);
      }

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Fully parallel LINQ version: the whole pipeline (split, filter, group via <c>ToLookup</c>,
    /// count, sort) runs with PLINQ.
    /// </summary>
    /// <remarks>
    /// Short and parallel, but <c>ToLookup</c> collects every occurrence of every word before counting,
    /// so memory usage and garbage collection are high. Shows that a parallel query can still be limited
    /// by memory allocation rather than by CPU.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsPLINQ()
    {
      Console.WriteLine(nameof(GetTopWordsPLINQ) + "...");

      return File.ReadLines(InputFile.FullName)
          .AsParallel()
          .SelectMany(l => l.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
          .Where(IsValidWord)
          .ToLookup(x => x, StringComparer.InvariantCultureIgnoreCase)
          .AsParallel()
          .Select(x => new { Word = x.Key, Count = (uint)x.Count() })
          .OrderByDescending(kv => kv.Count)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Word, kv => kv.Count);
    }

    /// <summary>
    /// Map/Reduce with PLINQ's <c>Aggregate</c> overload: every worker thread counts into its own
    /// private dictionary, and only at the end the partial results are merged into one.
    /// </summary>
    /// <remarks>
    /// The four lambdas correspond to the numbered comments in the code:
    /// #1 seed factory – creates one local dictionary per partition (thread);
    /// #2 map – counts the words of one line into the local dictionary, without any locking;
    /// #3 reduce – merges a local dictionary into the final result;
    /// #4 result selector – sorts the final result and takes the top entries.
    /// Because threads never share data while counting, no synchronization is needed, which usually
    /// makes this one of the fastest variants. The console output shows how many partitions PLINQ used.
    /// (The <c>++threadCount</c> counter is for demonstration only and is not thread-safe.)
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsPLINQMapReduce()
    {
      Console.WriteLine(nameof(GetTopWordsPLINQMapReduce) + "...");

      var threadCount = 0;
      return File.ReadLines(InputFile.FullName)
          .AsParallel()
          //.WithDegreeOfParallelism(12)
          .Aggregate(
              () => {
                Console.WriteLine($"Thread #{++threadCount}");
                return new Dictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);
              }, //#1
              (localDic, line) => //#2
              {
                foreach (var word in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
                {
                  if (!IsValidWord(word)) { continue; }
                  TrackWordsOccurrence(localDic, word);
                }
                return localDic;
              },
              (finalResult, localDic) => //#3
              {
                foreach (var pair in localDic)
                {
                  var key = pair.Key;
                  if (finalResult.ContainsKey(key))
                  {
                    finalResult[key] += pair.Value;
                  }
                  else
                  {
                    finalResult[key] = pair.Value;
                  }
                }
                return finalResult;
              },
              finalResult => {
                Console.WriteLine($"Total Threads #{threadCount}");

                return finalResult //#4
                      .OrderByDescending(kv => kv.Value)
                      .Take((int)TopCount)
                      .ToDictionary(kv => kv.Key, kv => kv.Value);
              }
          );
    }

    /// <summary>
    /// Parallel counting with PLINQ (<c>ForAll</c>, limited to 4 threads) where all threads write into
    /// one shared, thread-safe <see cref="ConcurrentDictionary{TKey, TValue}"/>.
    /// </summary>
    /// <remarks>
    /// <c>AddOrUpdate</c> inserts a word with count 1 or atomically increments the existing count.
    /// Simple to write and correct, but all threads compete for the same data structure, so frequent
    /// words cause contention. Compare it with the Map/Reduce variants, which avoid shared state.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsPLINQConcurrentDictionary()
    {
      Console.WriteLine(nameof(GetTopWordsPLINQConcurrentDictionary) + "...");

      var result = new ConcurrentDictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);

      File.ReadLines(InputFile.FullName)
          .AsParallel()
          .WithDegreeOfParallelism(4)
          .ForAll(line =>
          {
            foreach (var word in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
              if (!IsValidWord(word)) { continue; }
              result.AddOrUpdate(word, 1, (key, oldVal) => oldVal + 1);
            }
          });

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Producer/consumer pattern: a background task (producer) reads the file line by line into a
    /// bounded <see cref="BlockingCollection{T}"/>, while PLINQ with 12 workers (consumers) takes the
    /// lines out of the queue and counts the words into a <see cref="ConcurrentDictionary{TKey, TValue}"/>.
    /// </summary>
    /// <remarks>
    /// Reading (I/O) and processing (CPU) overlap in time. The bounded capacity of 10'000 lines provides
    /// back-pressure: if the consumers are slower, the producer blocks instead of filling up memory.
    /// <c>CompleteAdding()</c> signals the end of input so that the consumers can finish.
    /// <c>ParallelMergeOptions.NotBuffered</c> passes items on immediately instead of collecting them.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsPLINQProducerConsumer()
    {
      Console.WriteLine(nameof(GetTopWordsPLINQProducerConsumer) + "...");

      const int WorkerCount = 12;
      const int BoundedCapacity = 10000;
      var result = new ConcurrentDictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);

      // Setup the queue
      var blockingCollection = new BlockingCollection<string>(BoundedCapacity);

      // Declare the worker
      Action<string> work = line =>
      {
        foreach (var word in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
          if (!IsValidWord(word)) { continue; }
          result.AddOrUpdate(word, 1, (key, oldVal) => oldVal + 1);
        }
      };

      Task.Run(() =>
      {
        // Begin producing
        foreach (var line in File.ReadLines(InputFile.FullName))
        {
          blockingCollection.Add(line);
        }
        blockingCollection.CompleteAdding();
      });

      // Start consuming
      blockingCollection
          .GetConsumingEnumerable()
          .AsParallel()
          .WithDegreeOfParallelism(WorkerCount)
          .WithMergeOptions(ParallelMergeOptions.NotBuffered)
          .ForAll(work);

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Map/Reduce with <c>Parallel.ForEach</c>:
    /// every thread counts into a thread-local dictionary, and each local result is merged into the
    /// shared result exactly once at the end, protected by a <c>lock</c>.
    /// </summary>
    /// <remarks>
    /// Same idea as <see cref="GetTopWordsPLINQMapReduce"/>, but with the <c>Parallel</c> class:
    /// the local-init delegate creates the local dictionary, the body counts the words of one line,
    /// and the local-finally delegate merges. The <c>lock</c> is taken only once per thread, not once
    /// per word, so contention is minimal. Parallelism is limited to the number of logical CPU cores.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsParallelForEachMapReduce()
    {
      Console.WriteLine(nameof(GetTopWordsParallelForEachMapReduce) + "...");

      var result = new Dictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);
      Parallel.ForEach(
          File.ReadLines(InputFile.FullName),
          new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
          () => new Dictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase),
          (line, state, index, localDic) =>
          {
            foreach (var word in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
              if (!IsValidWord(word)) { continue; }
              TrackWordsOccurrence(localDic, word);
            }
            return localDic;
          },
          localDic =>
          {
            lock (result)
            {
              foreach (var pair in localDic)
              {
                var key = pair.Key;
                if (result.ContainsKey(key))
                {
                  result[key] += pair.Value;
                }
                else
                {
                  result[key] = pair.Value;
                }
              }
            }
          }
      );

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Parallel counting with <c>Parallel.ForEach</c>
    /// where every thread writes directly into one shared <see cref="ConcurrentDictionary{TKey, TValue}"/>.
    /// </summary>
    /// <remarks>
    /// The <c>Parallel</c> class counterpart of <see cref="GetTopWordsPLINQConcurrentDictionary"/>:
    /// easy to write, no explicit locks, but every word update goes through the shared thread-safe
    /// dictionary, which costs more than counting locally and merging once (Map/Reduce).
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsParallelForEachConcurrentDictionary()
    {
      Console.WriteLine(nameof(GetTopWordsParallelForEachConcurrentDictionary) + "...");

      var result = new ConcurrentDictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);
      Parallel.ForEach(
          File.ReadLines(InputFile.FullName),
          new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
          (line, state, index) =>
          {
            foreach (var word in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
              if (!IsValidWord(word)) { continue; }
              result.AddOrUpdate(word, 1, (key, oldVal) => oldVal + 1);
            }
          }
      );

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Hand-built producer/consumer: 12 long-running worker tasks consume lines from a bounded
    /// <see cref="BlockingCollection{T}"/>, while the calling thread acts as producer and reads the file.
    /// </summary>
    /// <remarks>
    /// Each worker loops over <c>GetConsumingEnumerable()</c>, which blocks while the queue is empty and
    /// ends once <c>CompleteAdding()</c> has been called and the queue is drained.
    /// <c>TaskCreationOptions.LongRunning</c> hints the scheduler to use dedicated threads instead of
    /// blocking thread-pool threads. <c>Task.WaitAll</c> waits until all workers are done.
    /// Shows the pattern explicitly, without PLINQ hiding the details.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsProducerConsumer()
    {
      Console.WriteLine(nameof(GetTopWordsProducerConsumer) + "...");

      const int WorkerCount = 12;
      const int BoundedCapacity = 10000;
      var result = new ConcurrentDictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);

      // Setup the queue
      var blockingCollection = new BlockingCollection<string>(BoundedCapacity);

      // Declare the worker
      Action work = () =>
      {
        foreach (var line in blockingCollection.GetConsumingEnumerable())
        {
          foreach (var word in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
          {
            if (!IsValidWord(word)) { continue; }
            result.AddOrUpdate(word, 1, (key, oldVal) => oldVal + 1);
          }
        }
      };

      // Start the workers
      var tasks = Enumerable.Range(1, WorkerCount).Select(n => Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
          .ToArray();

      // Begin producing
      foreach (var line in File.ReadLines(InputFile.FullName))
      {
        blockingCollection.Add(line);
      }
      blockingCollection.CompleteAdding();
      // End of producing

      // Wait for workers to finish their work
      Task.WaitAll(tasks);

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// The same producer/consumer pattern, but using the ready-made <c>ProducerConsumerQueue&lt;T&gt;</c>
    /// from the Easy.Common library, which manages the queue and the worker threads internally.
    /// </summary>
    /// <remarks>
    /// You only define what a worker does with one item, how many workers to run and the queue capacity.
    /// Exceptions inside a worker are reported via the <c>OnException</c> event instead of silently
    /// killing a thread. <c>Completion.Wait()</c> waits until all items have been processed.
    /// Lesson: for common patterns, a tested library reduces boilerplate and error-prone thread handling.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsProducerConsumerEasier()
    {
      Console.WriteLine(nameof(GetTopWordsProducerConsumerEasier) + "...");

      const int WorkerCount = 12;
      const int BoundedCapacity = 10000;
      var result = new ConcurrentDictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);

      // Declare the worker
      Action<string> work = line =>
      {
        foreach (var word in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
          if (!IsValidWord(word)) { continue; }
          result.AddOrUpdate(word, 1, (key, oldVal) => oldVal + 1);
        }
      };

      // Setup the queue
      var pcq = new ProducerConsumerQueue<string>(work, WorkerCount, BoundedCapacity);
      pcq.OnException += (sender, ex) => Console.WriteLine("Oooops: " + ex.Message);

      // Begin producing
      foreach (var line in File.ReadLines(InputFile.FullName))
      {
        pcq.Add(line);
      }
      pcq.CompleteAdding();
      // End of producing

      // Wait for workers to finish their work
      pcq.Completion.Wait();

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Pipeline built with TPL Dataflow: lines flow through linked blocks
    /// <c>BufferBlock</c> → <c>TransformManyBlock</c> (split line into words) → <c>BatchBlock</c>
    /// (group 5'000 words) → <c>ActionBlock</c> (count words with 12 parallel workers).
    /// </summary>
    /// <remarks>
    /// Each block is a separate stage with its own degree of parallelism and capacity, similar to an
    /// assembly line. Batching reduces per-item overhead for the counting stage. <c>SendAsync(...).Wait()</c>
    /// respects the bounded capacity (back-pressure). With <c>PropagateCompletion = true</c>, calling
    /// <c>Complete()</c> on the first block passes completion through the whole pipeline, so it is enough
    /// to wait for the last block's <c>Completion</c>.
    /// </remarks>
    /// <returns>The most frequent words with their counts, ordered descending by count.</returns>
    private static IDictionary<string, uint> GetTopWordsDataFlow()
    {
      Console.WriteLine(nameof(GetTopWordsDataFlow) + "...");

      const int WorkerCount = 12;
      var result = new ConcurrentDictionary<string, uint>(StringComparer.InvariantCultureIgnoreCase);
      const int BoundedCapacity = 10000;

      var bufferBlock = new BufferBlock<string>(
          new DataflowBlockOptions { BoundedCapacity = BoundedCapacity });

      var splitLineToWordsBlock = new TransformManyBlock<string, string>(
          line => line.Split(Separators, StringSplitOptions.RemoveEmptyEntries),
          new ExecutionDataflowBlockOptions
          {
            MaxDegreeOfParallelism = 1,
            BoundedCapacity = BoundedCapacity
          });

      var batchWordsBlock = new BatchBlock<string>(5000);

      var trackWordsOccurrencBlock = new ActionBlock<string[]>(words =>
      {
        foreach (var word in words)
        {
          if (!IsValidWord(word)) { continue; }
          result.AddOrUpdate(word, 1, (key, oldVal) => oldVal + 1);
        }
      },
          new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = WorkerCount });

      var defaultLinkOptions = new DataflowLinkOptions { PropagateCompletion = true };
      bufferBlock.LinkTo(splitLineToWordsBlock, defaultLinkOptions);
      splitLineToWordsBlock.LinkTo(batchWordsBlock, defaultLinkOptions);
      batchWordsBlock.LinkTo(trackWordsOccurrencBlock, defaultLinkOptions);

      // Begin producing
      foreach (var line in File.ReadLines(InputFile.FullName))
      {
        bufferBlock.SendAsync(line).Wait();
      }

      bufferBlock.Complete();
      // End of producing

      // Wait for workers to finish their work
      trackWordsOccurrencBlock.Completion.Wait();

      return result
          .OrderByDescending(kv => kv.Value)
          .Take((int)TopCount)
          .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Increments the count of <paramref name="word"/> in <paramref name="wordCounts"/>, or adds the
    /// word with a count of 1 if it is not yet present.
    /// </summary>
    /// <remarks>
    /// Not thread-safe: only call it with a dictionary that is used by a single thread
    /// (e.g. the sequential variant or a thread-local dictionary in the Map/Reduce variants).
    /// </remarks>
    /// <param name="wordCounts">The dictionary holding the counts so far.</param>
    /// <param name="word">The word to count.</param>
    private static void TrackWordsOccurrence(IDictionary<string, uint> wordCounts, string word)
    {
      if (wordCounts.TryGetValue(word, out uint count))
      {
        wordCounts[word] = count + 1;
      }
      else
      {
        wordCounts[word] = 1;
      }
    }

    /// <summary>
    /// Decides whether a word should be counted: it must not start with one of the
    /// <see cref="InvalidCharacters"/> and must not be a stop word (very common words such as
    /// "the", "and", "of" that carry no meaning), compared case-insensitively.
    /// </summary>
    /// <param name="word">The word to check; must not be empty.</param>
    /// <returns><c>true</c> if the word should be counted; otherwise <c>false</c>.</returns>
    private static bool IsValidWord(string word) => !InvalidCharacters.Contains(word[0]) && !StopWords.Contains(word);
  }
}