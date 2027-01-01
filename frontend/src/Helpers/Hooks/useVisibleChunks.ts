import { RefObject, useCallback, useEffect, useRef, useState } from 'react';
import { useAppDimensions } from 'App/appStore';
import { isLocked, onScrollUnlock } from 'Utilities/scrollLock';

const NO_CHUNKS = new Set<number>();

function useVisibleChunks(
  scrollerRef: RefObject<HTMLElement>,
  isEnabled: boolean
) {
  const { isSmallScreen } = useAppDimensions();
  const [visibleChunks, setVisibleChunks] = useState(NO_CHUNKS);
  const observerRef = useRef<IntersectionObserver | null>(null);
  const indexes = useRef(new Map<Element, number>());
  const refs = useRef(
    new Map<number, (element: HTMLDivElement | null) => void>()
  );

  useEffect(() => {
    if (!isEnabled) {
      setVisibleChunks(NO_CHUNKS);
      return undefined;
    }

    const observer = new IntersectionObserver(
      (entries) => {
        setVisibleChunks((current) => {
          let next = current;

          entries.forEach(({ target, isIntersecting }) => {
            const index = indexes.current.get(target);

            if (
              index === undefined ||
              next.has(index) === isIntersecting ||
              (!isIntersecting && isLocked())
            ) {
              return;
            }

            if (next === current) {
              next = new Set(current);
            }

            if (isIntersecting) {
              next.add(index);
            } else {
              next.delete(index);
            }
          });

          return next;
        });
      },
      {
        root: isSmallScreen ? null : scrollerRef.current,
        rootMargin: '100% 0px',
      }
    );

    indexes.current.forEach((_, element) => observer.observe(element));
    observerRef.current = observer;

    const unsubscribe = onScrollUnlock(() => {
      indexes.current.forEach((_, element) => {
        observer.unobserve(element);
        observer.observe(element);
      });
    });

    return () => {
      unsubscribe();
      observer.disconnect();
      observerRef.current = null;
    };
  }, [isEnabled, isSmallScreen, scrollerRef]);

  const getChunkRef = useCallback((index: number) => {
    let ref = refs.current.get(index);

    if (!ref) {
      let current: HTMLDivElement | null = null;

      ref = (element) => {
        if (current) {
          observerRef.current?.unobserve(current);
          indexes.current.delete(current);
        }

        current = element;

        if (element) {
          indexes.current.set(element, index);
          observerRef.current?.observe(element);
        }
      };

      refs.current.set(index, ref);
    }

    return ref;
  }, []);

  return { visibleChunks, getChunkRef };
}

export default useVisibleChunks;
